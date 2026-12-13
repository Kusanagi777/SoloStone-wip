using System;
using System.Collections.Generic;
using System.Linq;

// Combined Wild run, spec D9 (handoff/combined-wild/content-design.md): the admission rows of the Wild ruleset's own content
// (DungeonRunWild.cs, content-wild-v1.json), a method the table concatenates (DungeonRunAdmission.BuildRules). Every id is a
// borrowed, unscripted Tavern Brawl shell: two twist display cards (scope Rule) and the treasure, effect and tavern display
// shells (the run player's). The shell-less passive treasures and the ghost boss rows are not cards, so they have no row; every
// card of a ghost's deck is admitted for the boss by its own row or detection (c-wild-content A checks). Like every listed id, each
// shell joins a Wild-ruleset run's generated-card exclusion lists (no generation pool holds a non-collectible shell); the legacy and
// catalog lists leave these rows out (WildContentIds), so they stay byte-identical. Tests: c-wild-content.
internal static partial class DungeonRunAdmission
{
    // The ids of RulesWild: left out of the generated-card lists of a run that is not a Wild-ruleset run.
    private static readonly HashSet<string> WildContentIds = new HashSet<string>(RulesWild().SelectMany(r => r.Ids), StringComparer.Ordinal);

    /// <summary>
    /// True for a shell of the Wild ruleset's own content (<see cref="RulesWild"/>): its row lists it in a Wild-ruleset run's
    /// generated-card lists only, so a legacy or catalog run's lists stay as they were before the row.
    /// </summary>
    internal static bool IsWildContentShell(string id) => id != null && WildContentIds.Contains(id);

    private static AdmissionRule[] RulesWild() => new[]
    {
        new AdmissionRule
        {
            Family = "wild-global-rule", Admit = AdmitScope.Rule, Lift = NoneRule,
            Reason = "a Wild-ruleset twist both players play under for the whole match, public and resolved by the engine for both sides: "
                + "Format Chaos (TB_PickYourFate_5) adds a random scripted Legendary of the player's class or Neutral from the match's "
                + "generation pool (run exclusions honoured) to that player's hand at the start of each of that player's turns, and "
                + "Pack Rain (TB_PickYourFate_6) gives each player three random scripted cards of their class or Neutral at the real "
                + "pack rarity odds after both mulligans; every pick uses the game RNG and no hidden zone of the other side is read or "
                + "written (c-wild-content T checks)",
            Ids = new[] { "TB_PickYourFate_5", "TB_PickYourFate_6" },
        },
        new AdmissionRule
        {
            Family = "wild-run-content", Admit = AdmitScope.Player, Lift = "none: a Wild-ruleset run's own treasure, effect or tavern display shell; no boss deck or generation pool offers it",
            Reason = "the run player's Wild content shells: the Gemini Amulet, Illidari Blindfold and Format Chaos player enchantments "
                + "(TB_PickYourFate_1_Ench, TB_PickYourFate_3_Ench, TB_PickYourFate_5_Ench: a Hero Power cost aura, an Outcast cost aura "
                + "and a turn-start Legendary), the Every-Card Grimoire treasure spell (TB_014: Discover a card of any set, then shuffle "
                + "itself back), and the tavern display cards of the Wild Pack Stall, Meta Shipment and Era Swap (TB_Presents_001, "
                + "TB_SC20_001a, TB_012: never played, the run layer makes the deck change); each acts on public state or the "
                + "owner's own cards (c-wild-content X and V checks)",
            Ids = new[] { "TB_PickYourFate_1_Ench", "TB_PickYourFate_3_Ench", "TB_PickYourFate_5_Ench", "TB_014", "TB_Presents_001", "TB_SC20_001a", "TB_012" },
        },
    };
}
