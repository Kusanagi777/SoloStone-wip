using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using EngineCard = SabberStoneCore.Model.Card;

/// <summary>
/// Combined Wild run, spec D9 (handoff/combined-wild/content-design.md): the Wild ruleset's own content
/// (data/dungeon-run/content-wild-v1.json). <see cref="Apply"/> adds its rows to a parsed data set, each marked WildOnly: the
/// "Ghosts of the Meta" bosses (act II-III pools, full meta decks), the eight treasures, the three tavern options and the two
/// twists with their per-act twist pools. A Legacy-ruleset run never draws, rolls or is offered a WildOnly row, so its boss
/// sequence, twists, treasure offers and tavern offers are what they were before the file existed (c-wild-content L checks).
/// A caller that never applies the file (every older suite) sees no change at all.
/// </summary>
internal static class DungeonRunWildContent
{
    internal const int SchemaVersion = 1;
    internal const string Provenance = "WILD";
    /// <summary>The Wild Pack Stall's pack size and the Meta Shipment's card count.</summary>
    internal const int PackSize = 5, ShipmentCards = 2, EraSwapChoices = 3;

    /// <summary>Adds the file's rows to <paramref name="data"/> (after DungeonRunData.Parse, before the validator).</summary>
    internal static void Apply(DungeonRunData data, string json)
    {
        var root = Obj(NpcWorldJson.Parse(json));
        if (NpcWorldJson.Integer(root, "schemaVersion") != SchemaVersion) throw new InvalidDataException("content-wild-v1.json: unsupported schemaVersion");
        if (root.TryGetValue("bossDecks", out object decks) && decks != null)
            foreach (var pair in Obj(decks))
            {
                if (data.BossDecks.ContainsKey(pair.Key)) throw new InvalidDataException("content-wild-v1.json: boss deck " + pair.Key + " already exists");
                data.BossDecks[pair.Key] = ((IList)pair.Value).Cast<object>().Select(v => (string)v).ToList();
            }
        foreach (var row in NpcWorldJson.List(root, "bosses").Cast<object>().Select(Obj))
        {
            string id = NpcWorldJson.Text(row, "id");
            if (data.Bosses.Any(b => b.Id == id)) throw new InvalidDataException("content-wild-v1.json: boss " + id + " already exists");
            data.Bosses.Add(new DungeonRunBoss
            {
                Id = id, Name = NpcWorldJson.Text(row, "name"), HeroCard = NpcWorldJson.Text(row, "hero"), Power = NpcWorldJson.Text(row, "power", false),
                Deck = NpcWorldJson.Text(row, "deck"), Archetype = NpcWorldJson.Text(row, "archetype", false),
                Band = NpcWorldJson.Integer(row, "band", 2), Pools = NpcWorldJson.Strings(row, "pools", true),
                Provenance = "solostone", WildOnly = true,
            });
        }
        foreach (var row in NpcWorldJson.List(root, "treasures").Cast<object>().Select(Obj))
        {
            string id = NpcWorldJson.Text(row, "id");
            if (data.FindTreasure(id) != null) throw new InvalidDataException("content-wild-v1.json: treasure " + id + " already exists");
            data.Treasures.Add(new DungeonRunTreasure
            {
                Id = id, Rarity = NpcWorldJson.Text(row, "rarity"), Active = NpcWorldJson.Boolean(row, "active"),
                Tags = NpcWorldJson.Strings(row, "tags") ?? new List<string>(), Scope = ScopeOf(row),
                Needs = NpcWorldJson.Text(row, "needs", false), WildOnly = true,
            });
        }
        if (data.Tavern != null)
            foreach (var row in NpcWorldJson.List(root, "tavern").Cast<object>().Select(Obj))
            {
                var content = DungeonRunContent.Get(NpcWorldJson.Text(row, "content"));
                if (content.Kind != RunContentKind.TavernOption) throw new InvalidDataException("content-wild-v1.json: " + content.Key + " is not a tavern option");
                data.Tavern.Options.Add(new DungeonRunTavernOption
                {
                    Id = content.ShellId, Op = NpcWorldJson.Text(row, "op"), Cost = NpcWorldJson.Integer(row, "cost", 1),
                    Weight = NpcWorldJson.Integer(row, "weight", 1), WeightByAct = Ints(row, "weightByAct"), WildOnly = true,
                });
            }
        if (data.Schedules != null)
        {
            foreach (var row in NpcWorldJson.List(root, "rules").Cast<object>().Select(Obj))
            {
                var content = DungeonRunContent.Get(NpcWorldJson.Text(row, "content"));
                if (content.Kind != RunContentKind.Rule) throw new InvalidDataException("content-wild-v1.json: " + content.Key + " is not a rule");
                var rule = new DungeonRunGlobalRule
                {
                    Id = content.ShellId, Kind = NpcWorldJson.Text(row, "kind", false) ?? DungeonRunGlobalRule.KindTwist,
                    Provenance = NpcWorldJson.Text(row, "provenance", false) ?? Provenance,
                    Scope = NpcWorldJson.Text(row, "scope", false) ?? DungeonRunGlobalRule.ScopeAct,
                    Effect = NpcWorldJson.Text(row, "effect", false) ?? DungeonRunGlobalRule.EffectMatch,
                    Status = NpcWorldJson.Text(row, "status", false) ?? DungeonRunGlobalRule.StatusAdmitted,
                    Weight = NpcWorldJson.Integer(row, "weight", 1), WildOnly = true,
                    IncompatibleRules = NpcWorldJson.Strings(row, "incompatibleRules") ?? new List<string>(),
                    IncompatibleFlags = NpcWorldJson.Strings(row, "incompatibleFlags") ?? new List<string>(),
                    IncompatibleModifiers = NpcWorldJson.Strings(row, "incompatibleModifiers") ?? new List<string>(),
                };
                if (row.TryGetValue("exclusionReasons", out object reasons) && reasons != null)
                    foreach (var pair in Obj(reasons)) rule.ExclusionReasons[pair.Key] = (string)pair.Value;
                data.Schedules.Rules.Add(rule);
            }
            if (root.TryGetValue("twistPools", out object pools) && pools != null)
                foreach (var pair in Obj(pools))
                {
                    var schedule = data.Schedules.Find(pair.Key) ?? throw new InvalidDataException("content-wild-v1.json: unknown schedule " + pair.Key);
                    var acts = schedule.Acts.Where(a => !a.IsFinale).ToList();
                    var lists = ((IList)pair.Value).Cast<object>().ToList();
                    if (lists.Count > acts.Count) throw new InvalidDataException("content-wild-v1.json: " + pair.Key + " has " + acts.Count + " acts");
                    for (int i = 0; i < lists.Count; i++)
                        acts[i].WildTwistPool = ((IList)lists[i]).Cast<object>().Select(v => DungeonRunContent.Get((string)v).ShellId).ToList();
                }
        }
    }

    // ------------------------------------------------------------------ deck mechanics (treasure affinity and gating)

    /// <summary>
    /// The Wild mechanics a deck holds, as treasure tags (wild-buckets.json's detection): "highlander" (a "no duplicates" card),
    /// "jade" (a Jade Golem card), "cthun" (a C'Thun card), "quest" (a Quest, Sidequest or Questline), "outcast" (an Outcast
    /// card) and "corpse" (a Corpse card or any Death Knight card).
    /// </summary>
    internal static HashSet<string> DeckMechanics(IEnumerable<string> deck)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in (deck ?? Enumerable.Empty<string>()).Distinct(StringComparer.Ordinal))
        {
            EngineCard card;
            try { card = Cards.FromId(id); } catch { card = null; }
            if (card == null) continue;
            string text = DungeonRunValidator.MatchText(card.Text);
            if (text.Contains("no duplicates")) tags.Add("highlander");
            if (text.Contains("jade golem")) tags.Add("jade");
            if (text.Contains("c'thun") || card.Id == "OG_280") tags.Add("cthun");
            if (card.Tags.ContainsKey(GameTag.QUEST) || card.Tags.ContainsKey((GameTag)1192) || card.Tags.ContainsKey((GameTag)1725)) tags.Add("quest");
            if (card[GameTag.OUTCAST] == 1) tags.Add("outcast");
            if (card.Class == CardClass.DEATHKNIGHT || text.Contains("corpse")) tags.Add("corpse");
        }
        return tags;
    }

    /// <summary>The run deck's card ids (its records on an act run, else the legacy deck list).</summary>
    internal static IEnumerable<string> DeckOf(DungeonRunState state) =>
        state.Cards != null && state.Cards.Count > 0 ? state.Cards.Select(c => c.Id) : state.Deck ?? new List<string>();

    /// <summary>A Wild treasure's offer condition: a Wild-ruleset run, holding the mechanic the row "needs" (if any).</summary>
    internal static bool Offerable(DungeonRunTreasure t, DungeonRunState state) =>
        !t.WildOnly || state.Ruleset == DungeonRunRuleset.Wild && (t.Needs == null || DeckMechanics(DeckOf(state)).Contains(t.Needs));

    // ------------------------------------------------------------------ tavern pools (DungeonRunTavernNode ops wildPack, metaShipment, eraSwap)

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DungeonRun, Dictionary<string, List<string>>> Pools =
        new System.Runtime.CompilerServices.ConditionalWeakTable<DungeonRun, Dictionary<string, List<string>>>();

    private static List<string> Cached(DungeonRun run, string key, Func<List<string>> build)
    {
        var cache = Pools.GetValue(run, _ => new Dictionary<string, List<string>>(StringComparer.Ordinal));
        lock (cache)
        {
            if (!cache.TryGetValue(key, out var hit)) cache[key] = hit = build();
            return hit;
        }
    }

    private static bool OfRunClasses(EngineCard card, IReadOnlyList<string> classes) =>
        card.Class == CardClass.NEUTRAL || classes.Contains(card.Class.ToString());

    /// <summary>
    /// The universe cards of <paramref name="rarity"/> of the run's classes or Neutral that the run deck may take (DungeonRunDeck.AddError,
    /// and its Death Knight runes: DungeonRunDeck.RuneLegalAdds), ordinal id order: a Wild Pack Stall pack draws from them.
    /// </summary>
    internal static List<string> PackPool(DungeonRun run, DungeonRunState state, Rarity rarity)
    {
        var universe = run.UniverseFor(state);
        if (universe == null) return new List<string>();
        var classes = run.RunClasses(state);
        return DungeonRunDeck.RuneLegalAdds(run, state, Cached(run, "pack|" + rarity + "|" + string.Join("/", classes) + "|" + state.IsCatalogRun, () => universe.All
            .Where(c => c.Collectible && c.Rarity == rarity && OfRunClasses(c, classes)).Select(c => c.Id).Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal).Where(id => DungeonRunDeck.AddError(run, state, id, false, out _) == null).ToList()));
    }

    /// <summary>
    /// Every card of the run classes' usable meta recipes (meta-recipes-v1.json) the run deck may take (with its runes), ordinal id
    /// order. Meta Shipment draws its two cards so that they also keep the runes together.
    /// </summary>
    internal static List<string> MetaPool(DungeonRun run, DungeonRunState state)
    {
        var book = run.Data.MetaRecipes;
        if (book == null || run.UniverseFor(state) == null) return new List<string>();
        var classes = run.RunClasses(state);
        return DungeonRunDeck.RuneLegalAdds(run, state, Cached(run, "meta|" + string.Join("/", classes) + "|" + state.IsCatalogRun, () => classes.SelectMany(book.For).SelectMany(r => r.Cards)
            .Select(c => c.Id).Distinct(StringComparer.Ordinal).OrderBy(id => id, StringComparer.Ordinal)
            .Where(id => DungeonRunDeck.AddError(run, state, id, false, out _) == null).ToList()));
    }

    /// <summary>
    /// The cards Era Swap may turn the deck card <paramref name="uid"/> (id <paramref name="id"/>) into: universe cards of its class and
    /// printed Cost from another set that the run deck may take in its place (with its runes), ordinal id order.
    /// </summary>
    internal static List<string> EraTargets(DungeonRun run, DungeonRunState state, int uid, string id)
    {
        var card = DungeonRunDeck.BaseCard(id);
        var universe = run.UniverseFor(state);
        if (card == null || universe == null) return new List<string>();
        var classes = run.RunClasses(state);
        var same = Cached(run, "era|" + card.Class + "|" + card.Cost + "|" + string.Join("/", classes) + "|" + state.IsCatalogRun, () => universe.All
            .Where(c => c.Collectible && c.Class == card.Class && c.Cost == card.Cost).Select(c => c.Id).Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.Ordinal).Where(x => DungeonRunDeck.AddError(run, state, x, false, out _) == null).ToList());
        return DungeonRunDeck.RuneLegalAdds(run, state, same.Where(x => x != id && DungeonRunDeck.BaseCard(x)?.Set != card.Set).ToList(), uid);
    }

    /// <summary>The deck records Era Swap may take: not a treasure shell, with at least one target, record order.</summary>
    internal static List<DungeonRunCard> EraCandidates(DungeonRun run, DungeonRunState state) =>
        state.Cards.Where(c => c.Origin != DungeonRunDeck.OriginTreasure && EraTargets(run, state, c.Uid, c.Id).Count > 0).ToList();

    // ------------------------------------------------------------------ json helpers

    // A treasure's scope: only powers (Gemini Amulet, like LOOTA_802, is offered to a run whose power it can upgrade).
    private static DungeonRunScope ScopeOf(IDictionary<string, object> row) =>
        row.TryGetValue("scope", out object scope) && scope != null
            ? new DungeonRunScope { Powers = NpcWorldJson.Strings(Obj(scope), "powers") ?? new List<string>() }
            : new DungeonRunScope();

    private static IDictionary<string, object> Obj(object value) =>
        value as IDictionary<string, object> ?? throw new InvalidDataException("content-wild-v1.json: expected an object");

    private static int[] Ints(IDictionary<string, object> row, string key) =>
        row.TryGetValue(key, out object value) && value is IList list ? list.Cast<object>().Select(Convert.ToInt32).ToArray() : new int[0];
}
