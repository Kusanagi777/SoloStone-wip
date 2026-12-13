using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Excavate (cards wave 5; Showdown in the Badlands): "Excavate a treasure" adds a random Treasure to the hand. The Treasure's tier
    /// follows how many times the player excavated this game (a counter on the player, shared by every Excavate card): Common, Rare,
    /// Epic and then the player's class Legendary; after the last tier the cycle starts again. A class without a Legendary Treasure
    /// (Druid, Hunter, Priest, Demon Hunter) cycles Common, Rare, Epic only. "If you've Excavated twice" means two or more times.
    /// After each Excavate: Slagmaw the Slumbering wakes 2 turns sooner, and Pile of Bones is resummoned.
    /// </summary>
    public static class ExcavateRules
    {
        /// <summary>The number of Excavations of the player (private, on the controller).</summary>
        public const GameTag Count = (GameTag)31483;
        /// <summary>Pile of Bones' Deathrattles waiting for the next Excavation (private, on the controller).</summary>
        public const GameTag PilePending = (GameTag)31484;
        public static bool IsInternalTag(GameTag tag) => tag == Count || tag == PilePending;

        public const string PileId = "WW_324", PileEnchantmentId = "WW_324e", SlagmawId = "WW_375";

        private static readonly string[] Common = { "WW_001t4", "WW_001t3", "DEEP_999t1", "WW_001t18", "WW_001t", "WW_001t2" };
        private static readonly string[] Rare = { "WW_001t9", "WW_001t7", "DEEP_999t2", "WW_001t5", "WW_001t8", "WW_001t16" };
        private static readonly string[] Epic = { "WW_001t14", "WW_001t12", "WW_001t17", "WW_001t11", "WW_001t13", "DEEP_999t3" };
        public static readonly string[][] Tiers = { Common, Rare, Epic };

        /// <summary>The Legendary Treasure of the class (null when it has none).</summary>
        public static string Legendary(CardClass cardClass)
        {
            switch (cardClass)
            {
                case CardClass.DEATHKNIGHT: return "WW_001t26";
                case CardClass.MAGE: return "WW_001t24";
                case CardClass.PALADIN: return "DEEP_999t4";
                case CardClass.ROGUE: return "WW_001t23";
                case CardClass.SHAMAN: return "DEEP_999t5";
                case CardClass.WARLOCK: return "WW_001t25";
                case CardClass.WARRIOR: return "WW_001t27";
                default: return null;
            }
        }

        public static int Times(Controller controller) => controller[Count];
        public static bool Twice(Controller controller) => controller[Count] >= 2;

        /// <summary>The ids the next Excavation of the player chooses from.</summary>
        public static string[] NextPool(Controller controller)
        {
            string legendary = Legendary(controller.HeroClass);
            int cycle = legendary != null ? 4 : 3;
            int tier = Times(controller) % cycle;
            return tier < 3 ? Tiers[tier] : new[] { legendary };
        }

        /// <summary>Excavates a treasure for the controller; returns the Treasure added to the hand (null when the hand was full).</summary>
        public static IPlayable Excavate(Game game, Controller controller, IEntity source)
        {
            var pool = NextPool(controller);
            string id = CardSets.Standard.Wave4M4CardsGen.PickOne(game, pool);
            IPlayable treasure = null;
            if (!controller.HandZone.IsFull)
            {
                treasure = Entity.FromCard(controller, Cards.FromId(id));
                Generic.AddHandPhase.Invoke(controller, treasure);
            }
            controller[Count] = Times(controller) + 1;
            foreach (var m in controller.BoardZone.Where(m => m.Card.Id == SlagmawId && m.IsDormant).ToArray())
                DormantRules.Accelerate(m, 2);
            while (controller[PilePending] > 0)
            {
                controller[PilePending]--;
                var mark = controller.AppliedEnchantments?.FirstOrDefault(e => e.Card.Id == PileEnchantmentId);
                mark?.Remove();
                CardSets.Standard.Wave4M2CardsGen.Summon(game, controller, source, PileId);
            }
            return treasure;
        }
    }
}
