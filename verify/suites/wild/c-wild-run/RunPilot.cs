// The run player's fair pilot of the combined Wild run's suites (wild/c-wild-run, wild/c-wild-catalog links it).
using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Model;

/// <summary>
/// The run player's fair pilot: p9/c-bosspilot-run's RunPilot.Build, the same AI as the boss's from the run deck (AutoDeckPlan),
/// a personality that never concedes. Repeated (a few lines) rather than linked from there: that file also carries its run walk and
/// step-9 shims. Shared by wild/c-wild-run and wild/c-wild-catalog (linked).
/// </summary>
internal static class RunPilot
{
    internal static (LocalDeck Deck, DeckPlan Plan, NpcProfile Profile) Build(string tag, Card hero, IReadOnlyList<string> ids, Budget budget)
    {
        string deckId = "dungeon-player:" + tag;
        var deck = new LocalDeck(deckId, "Run player", hero.Id, "Run player", "Dungeon Run player", NpcDeckLibrary.StyleFor(DeckArchetype.Midrange),
            new string[0], ids.ToArray(), "dungeon-run");
        var entry = new NpcDeckEntry(deckId, 1, "Run player", hero.Class.ToString(), hero.Id, "dungeon-run", "dungeon-run", null,
            new NpcDeckTags(DeckArchetype.Midrange, 3, 1, 0, 3, LadderBand.Bronze, LadderBand.Legend), null,
            ids.GroupBy(id => id, StringComparer.Ordinal).Select(g => new NpcDeckCard(g.Key, g.Count())), new NpcDeckSideboard[0]);
        var plan = AutoDeckPlan.Derive(entry);
        var personality = new Personality(.6, 1.2, .25, .5, new EmoteProfile(0, 30), .5, 0, int.MaxValue);
        var profile = new NpcProfile("dungeon.player." + tag, 1, "Run player", deckId, null, 0, personality, NpcCatalog.All[0].Budget, plan.Id)
            .WithBudget(budget);
        return (deck, plan, profile);
    }
}
