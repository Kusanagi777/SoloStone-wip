using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;
// The client assembly has a global Card type that shadows the engine's (see LocalNativeText.cs).
using EngineCard = SabberStoneCore.Model.Card;

/// <summary>
/// Load-time checks of a retail adventure's data against the shared encounters (<see cref="DungeonRunData"/>), the engine and
/// the client. One line per error; any error makes the adventure unavailable with the reasons logged (never a broken match or
/// an empty playmat). <c>clientKnows</c> is ClientBridge.ClientKnowsCard in the game and <c>_ =&gt; true</c> in headless tests.
/// </summary>
internal static class RetailAdventureValidator
{
    /// <summary>Every class starter holds exactly this many cards (design: one fixed 10-card starter per class).</summary>
    internal const int StarterSize = 10;

    internal static List<string> Validate(RetailAdventureData d, DungeonRunData shared, Func<string, bool> clientKnows)
    {
        var errors = new List<string>();
        if (d == null) { errors.Add("no data"); return errors; }
        if (shared == null) { errors.Add("no shared Dungeon Run data"); return errors; }
        clientKnows = clientKnows ?? (_ => true);
        var checkedCards = new Dictionary<string, string>(StringComparer.Ordinal);

        // A card the engine and the client both know. Each id is checked once; the first place it is named is reported.
        void Card(string id, string where, bool implemented = false)
        {
            if (string.IsNullOrEmpty(id)) { errors.Add(where + ": empty card id"); return; }
            if (checkedCards.ContainsKey(id)) return;
            checkedCards[id] = where;
            EngineCard card = null;
            try { card = Cards.FromId(id); } catch (Exception) { }
            if (card == null) errors.Add(where + ": " + id + " is not an engine card");
            else if (implemented && !card.Implemented) errors.Add(where + ": " + id + " is not implemented in the engine");
            if (!clientKnows(id)) errors.Add(where + ": " + id + " is not a card the client knows");
        }

        // Classes: hero, power, its Justicar's Ring form (the engine's table must agree), starter.
        foreach (var c in d.Classes)
        {
            string at = "class " + c.Class;
            Card(c.Hero, at + " hero");
            Card(c.Power, at + " power");
            if (c.UpgradedPower != null)
            {
                Card(c.UpgradedPower, at + " upgraded power");
                if (!DungeonRunContent.HeroPowerUpgrades.TryGetValue(c.Power, out string engineForm) || engineForm != c.UpgradedPower)
                    errors.Add(at + ": upgraded power " + c.UpgradedPower + " is not the engine's Justicar's Ring form of " + c.Power + " (" + (engineForm ?? "none") + ")");
            }
            if (c.Starter.Count != StarterSize) errors.Add(at + ": starter has " + c.Starter.Count + " cards, not " + StarterSize);
            foreach (var id in c.Starter) Card(id, at + " starter", implemented: true);
        }

        // Rounds: every pool id is a LOOT-style encounter of this adventure with no flag the retail plan does not carry.
        var encounters = shared.Bosses.Where(b => b.IsEncounter).ToDictionary(b => b.Id, StringComparer.Ordinal);
        foreach (var r in d.Rounds)
        {
            string at = "round " + r.Round;
            if (r.Pool.Count == 0) errors.Add(at + ": empty pool");
            if (r.Pool.Distinct(StringComparer.Ordinal).Count() != r.Pool.Count) errors.Add(at + ": a pool id is listed twice");
            foreach (var id in r.Pool)
            {
                if (!encounters.TryGetValue(id, out var boss) || boss.Provenance != d.Id)
                {
                    errors.Add(at + ": " + id + " is not a " + d.Id + " encounter");
                    continue;
                }
                foreach (string flag in UnsupportedFlags(boss)) errors.Add(at + ": " + id + " has " + flag + ", which the retail plan does not carry");
                Card(boss.HeroCard, at + " " + id + " hero");
            }
            foreach (var w in r.Weights)
            {
                if (!r.Pool.Contains(w.Key)) errors.Add(at + ": weight for " + w.Key + ", which is not in the pool");
                if (w.Value <= 0) errors.Add(at + ": weight for " + w.Key + " is not positive");
            }
            if (r.BossManaBonus < 0) errors.Add(at + ": negative boss mana bonus");
        }

        // Treasures: a run treasure of the shared data with its run content, or an ordinary engine card.
        foreach (var pool in d.TreasurePools)
            foreach (var t in pool.Value)
            {
                string at = "treasure pool " + pool.Key + " " + t.Id;
                if (t.Card)
                {
                    Card(t.Id, at, implemented: true);
                    continue;
                }
                if (shared.FindTreasure(t.Id) == null) errors.Add(at + ": not a treasure of the shared Dungeon Run data");
                if (!DungeonRunContent.TryGet(t.Id, out _)) errors.Add(at + ": no DungeonRunContent entry");
                Card(t.Id, at);
                foreach (var cls in t.Classes) if (d.FindClass(cls) == null) errors.Add(at + ": class " + cls + " is not a class of the adventure");
            }
        foreach (var p in d.Picks)
        {
            if (!d.TreasurePools.TryGetValue(p.Pool, out var entries)) errors.Add("pick after round " + p.AfterRound + ": no pool " + p.Pool);
            else if (entries.Count < d.TreasureOffer.Options) errors.Add("pick after round " + p.AfterRound + ": pool " + p.Pool + " is smaller than an offer");
            if (p.AfterRound < 1 || p.AfterRound >= d.Rounds.Count) errors.Add("pick after round " + p.AfterRound + ": not between two rounds");
        }

        // Buckets: every class has enough, each title and member is a known card.
        foreach (var c in d.Classes)
        {
            int count = d.BucketsOf(c.Class).Count();
            if (count < d.Loot.Offers) errors.Add("class " + c.Class + ": " + count + " loot buckets, fewer than an offer of " + d.Loot.Offers);
        }
        foreach (var b in d.Buckets)
        {
            string at = "bucket " + b.Title;
            if (d.FindClass(b.Class) == null) errors.Add(at + ": class " + b.Class + " is not a class of the adventure");
            if (b.Members.Count == 0) errors.Add(at + ": no members");
            Card(b.Title, at + " title");
            foreach (var id in b.Members) Card(id, at + " member");
        }

        // Boss decks restored for the retail run (Task 3): only pool encounters, only known cards.
        foreach (var deck in d.BossDecks)
        {
            string at = "boss deck " + deck.Key;
            if (!d.Rounds.Any(r => r.Pool.Contains(deck.Key))) errors.Add(at + ": not an encounter of any round");
            foreach (var id in deck.Value.Cards) Card(id, at, implemented: true);
        }

        // Encounter rulings: a "room" encounter's row must carry the engine's room rule, so its deck is never drawn or played.
        foreach (var rule in d.EncounterRules)
        {
            string at = "encounter rule " + rule.Key;
            if (!d.Rounds.Any(r => r.Pool.Contains(rule.Key))) errors.Add(at + ": not an encounter of any round");
            else if (encounters.TryGetValue(rule.Key, out var boss) && rule.Value.Rule == RetailAdventureData.RuleRoom && !boss.HasFlag(DungeonRunEncounterData.Room))
                errors.Add(at + ": the encounter has no room flag, so its deck would be played");
            if (d.BossDecks.ContainsKey(rule.Key)) errors.Add(at + ": a room encounter has no restored deck to play");
        }

        // Sources: every reference resolves to a source of an accepted kind.
        foreach (var reference in d.SourceRefs)
        {
            if (reference.Value == null || !d.Sources.TryGetValue(reference.Value, out string value))
                errors.Add(reference.Key + ": source " + (reference.Value ?? "(none)") + " is not a key of sources");
            else if (!IsSource(value))
                errors.Add("sources." + reference.Value + ": not a URL, a \"client ...\" row or an \"owner <date>\" ruling");
        }
        foreach (var p in d.Provisional)
            if (string.IsNullOrEmpty(p.Path) || string.IsNullOrEmpty(p.Question)) errors.Add("provisional: an entry without a path or question");
        return errors;
    }

    /// <summary>The encounter's flags that a retail plan does not carry: persistent damage, a shrine variant, a relay.</summary>
    internal static IEnumerable<string> UnsupportedFlags(DungeonRunBoss boss)
    {
        if (boss.HasFlag(DungeonRunEncounterData.PersistentDamage)) yield return "flag " + DungeonRunEncounterData.PersistentDamage;
        if (boss.Variants.Count > 0 || boss.HasFlag(DungeonRunEncounterData.ShrineFlag)) yield return "a shrine variant";
        if (boss.Relay.Count > 0 || boss.HasFlag(DungeonRunEncounterData.Relay)) yield return "a relay";
    }

    internal static bool IsSource(string value) =>
        value != null && (value.StartsWith("https://", StringComparison.Ordinal) || value.StartsWith("client ", StringComparison.Ordinal)
            || value.StartsWith("owner ", StringComparison.Ordinal));
}
