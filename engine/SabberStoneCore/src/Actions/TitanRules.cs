using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Titan (cards wave 5; TITANS): a Titan minion uses 1 of its 3 abilities instead of attacking, each ability once; only after all
    /// three it attacks like any minion. The framework is the Old Gods' ability action (OldGodRules: the player action ActivateOldGodTask,
    /// the ability rows as a choice, the used abilities as a bit mask on the minion, copied with the minion and reset when it leaves
    /// play), as the launch of a Starship already is: no new task type. Differences, all read from the wiki page: a Titan needs an
    /// action like an attack (it has Charge in effect, its ability counts as the attack of the turn, Windfury allows two actions, a
    /// Frozen Titan skips its action, a Titan that can't attack can't use abilities, a silenced Titan can attack but not use
    /// abilities); an ability that needs a target can only be chosen while it has one; ability damage is the Titan's own damage (no
    /// Spell Damage, Lifesteal and Poisonous apply). The ability rows are hidden spells (HIDE_STATS) the choice shows. "After this
    /// uses an ability" is a per-Titan step run when the ability resolved. The cards declare their abilities, availability and recipe.
    /// </summary>
    public static class TitanRules
    {
        public const GameTag TitanTag = (GameTag)2772;
        /// <summary>The power multiplier of Norgannon ("double the power of the other abilities"), a private tag of the minion.</summary>
        public const GameTag Power = (GameTag)31510;
        public static bool IsInternalTag(GameTag tag) => tag == Power;

        private static readonly Dictionary<string, string[]> Abilities = new Dictionary<string, string[]>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Func<Minion, int, bool>> Usables = new Dictionary<string, Func<Minion, int, bool>>(StringComparer.Ordinal);
        private static readonly Dictionary<string, SuspendableTask> Recipes = new Dictionary<string, SuspendableTask>(StringComparer.Ordinal);

        public static void Declare(string id, string[] abilities, Func<Minion, int, bool> usable, SuspendableTask recipe)
        {
            Abilities[id] = abilities;
            if (usable != null) Usables[id] = usable;
            Recipes[id] = recipe;
        }

        public static bool IsTitan(string id) => id != null && Abilities.ContainsKey(id);
        public static string[] Catalog(string id) => id != null && Abilities.TryGetValue(id, out var list) ? list : Array.Empty<string>();
        public static SuspendableTask RecipeOf(string id) => id != null && Recipes.TryGetValue(id, out var recipe) ? recipe : null;

        /// <summary>Whether the ability can be chosen now (an ability that needs a target needs one).</summary>
        public static bool Usable(Minion body, int index) =>
            !Usables.TryGetValue(body.Card.Id, out var usable) || usable(body, index);

        /// <summary>A Titan card (a Titan can't be generated at random; effects that give one pick from this pool).</summary>
        public static bool IsTitanCard(Card card) => card.Type == CardType.MINION && card[TitanTag] == 1;

        /// <summary>
        /// Retail (hearthstone.wiki.gg, Titan): "Titans can't be randomly summoned, transformed into, Discovered, or generated."
        /// Only an effect that names a Titan gives one (The Azerite Hawk, through <see cref="Pool"/>).
        /// </summary>
        public static bool Generatable(Card card) => !IsTitanCard(card);

        public static Card[] Pool(IEntity source) => Cards.All.Where(c => IsTitanCard(c) && c.Collectible && c.Implemented
            && Cards.IsFormatLegal(c, source.Game.FormatType) && CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c))
            .GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        internal static void ResetState(IPlayable body) => body.NativeTags.Remove(Power);

        /// <summary>The power multiplier of Norgannon's abilities (1, doubled after each ability he uses).</summary>
        public static int Multiplier(Minion body) => Math.Max(1, body[Power]);

        /// <summary>Amitus, the Peacekeeper (TTN_858): the minions of its owner can't take more than 2 damage at a time.</summary>
        internal static bool CapsDamage(Minion minion) => minion.Controller.BoardZone.Any(m => m.Card.Id == "TTN_858" && !m.IsSilenced
            && !m.IsDormant && !m.ToBeDestroyed);
    }
}
