using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 7 (facts/README.md, ninth exception): the starting decks of Zayle, Shadow Cloak, the thirteen hands of Harth Stonebrew
    /// and the draw rule of Opportunity Knocks (one of Cho'gall's anomalies). The anomalies themselves, Harth's Battlecry and the other
    /// scripts are in <c>CardSets/Standard/Wave7CardsGen.cs</c>. Everything here is data or a pure function of the game: no state of its own.
    /// </summary>
    public static class Wave7Rules
    {
        /// <summary>Controller tag on player 1: 0 no anomaly, 1 a Cho'gall rolled no anomaly (a second one corrupts for sure), 2 the game is corrupted.</summary>
        public const GameTag AnomalyState = (GameTag)35990;

        /// <summary>Controller tag on player 1: the dbf id of the anomaly that corrupted the game.</summary>
        public const GameTag AnomalyCard = (GameTag)35991;

        /// <summary>Controller tag: 1 once Harth Stonebrew has replaced this player's hand (once per game, for every copy).</summary>
        public const GameTag HarthUsed = (GameTag)35992;

        public const string Zayle = "DAL_800";

        /// <summary>The five EVIL Decks of Zayle, Shadow Cloak (hearthstone.wiki.gg, lists of patch 17.0.0.44222): the deck's class and its 30 cards, in the order of the lists.</summary>
        internal static readonly (string Name, CardClass Class, string[] Cards)[] ZayleDecks =
        {
            ("Lazul EVIL Deck", CardClass.PRIEST, new[] { "EX1_332", "EX1_332", "DRG_301", "DRG_301", "DAL_723", "DAL_723", "ULD_191", "ULD_191", "EX1_045", "EX1_045", "DAL_735", "DAL_735", "ULD_271", "ULD_271", "ULD_196", "ULD_196", "DAL_434", "DAL_434", "CS1_112", "CS1_112", "CS2_181", "CS2_181", "DAL_729", "DAL_040", "DAL_040", "ULD_262", "ULD_268", "ULD_268", "DAL_065", "DAL_065" }),
            ("Togwaggle EVIL Deck", CardClass.ROGUE, new[] { "CS2_072", "CS2_072", "EX1_145", "EX1_145", "EX1_144", "EX1_144", "DRG_035", "DRG_035", "ULD_186", "ULD_186", "EX1_012", "DAL_400", "DAL_400", "EX1_124", "EX1_124", "EX1_129", "EX1_129", "EX1_581", "EX1_613", "DAL_415", "DAL_415", "EX1_134", "EX1_134", "YOD_035", "DAL_416", "DAL_416", "DAL_720", "DAL_720", "DRG_037", "DAL_417" }),
            ("Hagatha EVIL Deck", CardClass.SHAMAN, new[] { "DAL_071", "DAL_071", "ULD_291", "DAL_433", "DAL_433", "DAL_400", "DAL_400", "ULD_276", "ULD_276", "ULD_157", "ULD_157", "ULD_158", "ULD_158", "DAL_432", "CS2_053", "EX1_575", "EX1_575", "ULD_209", "ULD_209", "ULD_170", "ULD_170", "YOD_035", "DAL_546", "DAL_009", "DAL_009", "ULD_178", "DAL_431", "DAL_752", "ULD_169", "ULD_169" }),
            ("Rafaam EVIL Deck", CardClass.WARLOCK, new[] { "EX1_302", "EX1_302", "ULD_140", "DAL_602", "DAL_602", "ULD_157", "ULD_157", "YOD_025", "YOD_025", "DRG_204", "DRG_204", "CS2_117", "CS2_062", "CS2_062", "CS2_057", "CS2_057", "ULD_275", "ULD_275", "DAL_551", "DAL_551", "EX1_309", "EX1_309", "DAL_185", "DAL_185", "DAL_422", "DRG_208", "DAL_592", "DAL_592", "DAL_607", "EX1_312" }),
            ("Boom EVIL Deck", CardClass.WARRIOR, new[] { "YOD_023", "YOD_023", "EX1_410", "EX1_410", "ULD_195", "ULD_195", "EX1_606", "EX1_606", "YOD_024", "YOD_024", "DAL_060", "DAL_060", "DRG_020", "DRG_020", "ULD_708", "ULD_708", "DRG_022", "DRG_022", "DAL_770", "DAL_770", "ULD_206", "ULD_206", "DAL_063", "DAL_063", "EX1_407", "EX1_407", "DAL_064", "DAL_592", "DAL_592", "DRG_026" }),
        };

        /// <summary>The thirteen hands of Harth Stonebrew (hearthstone.wiki.gg), eight cards each, in the order they sit in the hand (left to right).</summary>
        internal static readonly string[][] HarthHands =
        {
            // Death Knight - Blood
            new[] { "RLK_730", "RLK_741", "RLK_720", "RLK_706", "RLK_051", "LEG_RLK_125", "RLK_087", "LEG_RLK_071" },
            // Death Knight - Frost
            new[] { "RLK_512", "RLK_713", "TSC_052", "RLK_063", "RLK_015", "RLK_025", "RLK_223", "RLK_042" },
            // Death Knight - Unholy
            new[] { "TSC_069", "RLK_707", "RLK_062", "RLK_970", "RLK_958", "RLK_225", "RLK_018", "RLK_061" },
            // Demon Hunter (Ci'Cigi versions)
            new[] { "TOY_400t3", "TOY_401t", "TOY_400t7", "TOY_401t2", "TOY_400t6", "TOY_400t4", "TOY_400t5", "TOY_400t8" },
            // Druid
            new[] { "LOOT_541", "LOOT_392", "ICC_832", "EX1_161", "GIL_198", "LOOT_051", "ICC_054", "LOOT_054" },
            // Hunter
            new[] { "LOOT_080", "LOOT_079", "EX1_533", "EX1_610", "CORE_KAR_004", "ICC_828", "CORE_KAR_006", "CORE_EX1_611" },
            // Mage
            new[] { "EX1_561", "EX1_295", "CS2_026", "NEW1_021", "CS2_031", "CS2_029", "CS2_024", "EX1_559" },
            // Paladin
            new[] { "BT_334", "BT_026", "BT_024", "SCH_248", "YOP_011", "BT_011", "BT_025", "BT_020" },
            // Priest
            new[] { "DRG_660", "BT_198", "DRG_099", "DRG_050", "DRG_242", "DRG_303", "DRG_300", "DRG_246" },
            // Rogue
            new[] { "EX1_049", "BRM_007", "EX1_145", "EX1_050", "LOE_077", "GVG_069", "EX1_144", "VAN_NEW1_004" },
            // Shaman
            new[] { "LOOT_373", "CORE_ICC_466", "LOOT_358", "CORE_UNG_205", "CORE_LOOT_516", "CORE_GIL_622", "GIL_820", "UNG_025" },
            // Warlock
            new[] { "LOOT_420", "LOOT_161", "ICC_831", "CORE_EX1_564", "EX1_310", "LOOT_368", "CORE_ICC_041", "LOOT_017" },
            // Warrior
            new[] { "EX1_400", "BRM_019", "EX1_607", "CORE_CS2_108", "CORE_EX1_604", "FP1_021", "BRM_028", "CORE_EX1_084" },
        };

        /// <summary>
        /// Zayle: a player whose deck holds Zayle starts with one of the five decks instead (chosen at random, Zayle is not in it) and with
        /// the standard hero of the deck's class. Runs before the starting decks are recorded and before anything is dealt.
        /// </summary>
        internal static void PrepareStartingDecks(Game game)
        {
            foreach (var owner in new[] { game.Player1, game.Player2 })
            {
                var source = owner.DeckZone.FirstOrDefault(e => e.Card.Id == Zayle);
                if (source == null) continue;
                int pick = game.Random.Next(ZayleDecks.Length);
                game.OnRandomHappened(true);
                var deck = ZayleDecks[pick];
                var old = owner.DeckZone.ToArray();
                // Created straight into the deck, like every other starting deck card (an anonymous DECK FULL_ENTITY).
                foreach (string id in deck.Cards)
                    Entity.FromCard(owner, Cards.FromId(id), new EntityData { [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id }, owner.DeckZone);
                foreach (var entity in old)
                {
                    owner.DeckZone.Remove(entity);
                    owner.SetasideZone.Add(entity);
                }
                var hero = Cards.HeroCard(deck.Class);
                if (owner.Hero.Card.Id != hero.Id) owner.AddHeroAndPower(hero);
                // The player is of the deck's class from now on (BaseClass, set from the submitted hero, drives "your class" pools).
                owner.BaseClass = owner.HeroClass;
            }
        }

        /// <summary>
        /// Opportunity Knocks (the anomaly's enchantment TTN_002t44e on the controller): the first card drawn on the controller's turn is one
        /// it can afford to play. Null when the rule does not apply (the card the ordinary draw takes is fine), else the card to draw.
        /// </summary>
        internal static IPlayable OpportunityPick(Controller controller)
        {
            if (controller.NumCardsDrawnThisTurn != 0 || controller.Game.CurrentPlayer != controller || controller.DeckZone.IsEmpty) return null;
            var enchantments = controller.AppliedEnchantments;
            if (enchantments == null || !enchantments.Any(e => e.Card.Id == "TTN_002t44e")) return null;
            int mana = controller.RemainingMana;
            if (!controller.DeckZone.DrawWithRandom && controller.DeckZone.TopCard.Cost <= mana) return null;
            var affordable = controller.DeckZone.Where(p => p.Cost <= mana).ToList();
            if (affordable.Count == 0) return null;
            controller.Game.OnRandomHappened(true);
            return affordable[controller.Game.Random.Next(affordable.Count)];
        }
    }
}
