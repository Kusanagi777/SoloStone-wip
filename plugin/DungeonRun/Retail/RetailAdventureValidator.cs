using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Enums;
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
        bool shrines = d.HasShrines;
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
            Card(c.Power, at + " power", implemented: true);
            if (c.UpgradedPower != null)
            {
                Card(c.UpgradedPower, at + " upgraded power");
                if (!DungeonRunContent.HeroPowerUpgrades.TryGetValue(c.Power, out string engineForm) || engineForm != c.UpgradedPower)
                    errors.Add(at + ": upgraded power " + c.UpgradedPower + " is not the engine's Justicar's Ring form of " + c.Power + " (" + (engineForm ?? "none") + ")");
            }
            // A shrine adventure's starters are the shrines' (its class rows may list none).
            if (c.Starter.Count != StarterSize && !(shrines && c.Starter.Count == 0))
                errors.Add(at + ": starter has " + c.Starter.Count + " cards, not " + StarterSize);
            foreach (var id in c.Starter) Card(id, at + " starter", implemented: true);
        }

        // Rounds: every pool id (and every class pool id) is a LOOT-style encounter of this adventure with no flag the retail
        // plan does not carry.
        var encounters = shared.Bosses.Where(b => b.IsEncounter).ToDictionary(b => b.Id, StringComparer.Ordinal);
        bool InAnyRound(string id) => d.Rounds.Any(r => r.Pool.Contains(id) || r.ClassPools.Values.Any(p => p.Contains(id)));
        void Encounter(string id, string at)
        {
            if (!encounters.TryGetValue(id, out var boss) || boss.Provenance != d.Id)
            {
                errors.Add(at + ": " + id + " is not a " + d.Id + " encounter");
                return;
            }
            foreach (string flag in UnsupportedFlags(boss, shrines)) errors.Add(at + ": " + id + " has " + flag + ", which the retail plan does not carry");
            Card(boss.HeroCard, at + " " + id + " hero");
        }
        foreach (var r in d.Rounds)
        {
            string at = "round " + r.Round;
            if (r.Pool.Count == 0) errors.Add(at + ": empty pool");
            if (r.Pool.Distinct(StringComparer.Ordinal).Count() != r.Pool.Count) errors.Add(at + ": a pool id is listed twice");
            foreach (var id in r.Pool) Encounter(id, at);
            foreach (var cp in r.ClassPools)
            {
                string cat = at + " class pool " + cp.Key;
                if (d.FindClass(cp.Key) == null) errors.Add(cat + ": " + cp.Key + " is not a class of the adventure");
                var pool = RetailRun.PoolFor(r, cp.Key);
                if (pool.Distinct(StringComparer.Ordinal).Count() != pool.Count) errors.Add(cat + ": an id is listed twice in the pool and the class pool");
                foreach (var id in cp.Value) Encounter(id, cat);
            }
            foreach (var w in r.Weights)
            {
                if (!r.Pool.Contains(w.Key)) errors.Add(at + ": weight for " + w.Key + ", which is not in the pool");
                if (w.Value <= 0) errors.Add(at + ": weight for " + w.Key + " is not positive");
            }
            if (r.BossManaBonus < 0) errors.Add(at + ": negative boss mana bonus");
            // A shrine adventure's round names its boss shrine tier and its champion deck rule; any other round names neither.
            if (shrines)
            {
                if (!RetailAdventureData.Tiers.Contains(r.ShrineTier)) errors.Add(at + ": shrine tier " + (r.ShrineTier ?? "(none)") + " is not low, med or high");
                if (!RetailAdventureData.DeckRules.Contains(r.DeckRule)) errors.Add(at + ": deck rule " + (r.DeckRule ?? "(none)") + " is not a champion deck rule");
            }
            else if (r.ShrineTier != null || r.DeckRule != null) errors.Add(at + ": a shrine tier or deck rule in an adventure without shrines");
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
                // A shrine adventure's shrine upgrades (TRLA_801-809): the shared data's upgrade table and the engine's script.
                if (shrines && shared.ShrineUpgrades.Contains(t.Id))
                {
                    if (!DungeonRunShrines.ScriptedUpgrades.ContainsKey(t.Id)) errors.Add(at + ": a shrine upgrade the engine does not script");
                    Card(t.Id, at);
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

        // Boss decks restored for the retail run (Task 3): only pool encounters, only known cards, a deck size the encounter
        // decks allow, and every card admitted for a boss by the combined mode's table or lifted for a boss by this adventure.
        var bossLifts = new HashSet<string>(d.AdmissionLifts.Where(l => l.Scope == RetailAdventureData.LiftBoss).Select(l => l.Id), StringComparer.Ordinal);
        foreach (var deck in d.BossDecks)
        {
            string at = "boss deck " + deck.Key;
            if (!InAnyRound(deck.Key)) errors.Add(at + ": not an encounter of any round");
            int n = deck.Value.Cards.Count;
            if (n < DungeonRunEncounterData.MinDeck || n > DungeonRunEncounterData.MaxDeck)
                errors.Add(at + ": " + n + " cards, not " + DungeonRunEncounterData.MinDeck + " to " + DungeonRunEncounterData.MaxDeck);
            foreach (var id in deck.Value.Cards) Card(id, at, implemented: true);
            foreach (var id in deck.Value.Cards.Distinct(StringComparer.Ordinal))
            {
                if (bossLifts.Contains(id)) continue;
                EngineCard card = null;
                try { card = Cards.FromId(id); } catch (Exception) { }
                if (card == null) continue;
                var verdict = DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true);
                if (!verdict.Admitted) errors.Add(at + ": " + id + " is not admitted for a boss (" + verdict.Reason + ") and not lifted");
            }
            foreach (var e in SabberStoneCore.Actions.FabledRules.DeckErrors(deck.Value.Cards)) errors.Add(at + ": " + e);
        }

        // Shrines: each a scripted run shrine of a data class with a 10-card implemented starter; every class has one of each tier.
        foreach (var x in d.Shrines)
        {
            string at = "shrine " + x.Id;
            Card(x.Id, at);
            if (!ShrineRules.IsScripted(x.Id)) errors.Add(at + ": not a run shrine the engine scripts");
            if (d.FindClass(x.Class) == null) errors.Add(at + ": class " + x.Class + " is not a class of the adventure");
            if (!RetailAdventureData.Tiers.Contains(x.Tier)) errors.Add(at + ": tier " + (x.Tier ?? "(none)") + " is not low, med or high");
            if (x.StarterDeckId <= 0) errors.Add(at + ": no starter DECK row");
            if (x.Starter.Count != StarterSize) errors.Add(at + ": starter has " + x.Starter.Count + " cards, not " + StarterSize);
            foreach (var id in x.Starter) Card(id, at + " starter", implemented: true);
        }
        if (shrines)
            foreach (var c in d.Classes)
                foreach (string tier in RetailAdventureData.Tiers)
                {
                    int n = d.Shrines.Count(x => x.Class == c.Class && x.Tier == tier);
                    if (n != 1) errors.Add("class " + c.Class + ": " + n + " shrines of tier " + tier + ", not 1");
                }

        // Champions: one per class, each an encounter of a round whose row carries the shrine flag, with its retail deck lists.
        foreach (var champion in d.Champions)
        {
            string at = "champion " + champion.Key;
            if (d.FindClass(champion.Key) == null) errors.Add(at + ": " + champion.Key + " is not a class of the adventure");
            if (!encounters.TryGetValue(champion.Value, out var boss) || boss.Provenance != d.Id) errors.Add(at + ": " + champion.Value + " is not a " + d.Id + " encounter");
            else if (!boss.HasFlag(DungeonRunEncounterData.ShrineFlag)) errors.Add(at + ": " + champion.Value + " has no shrine flag");
            if (!InAnyRound(champion.Value)) errors.Add(at + ": " + champion.Value + " is not an encounter of any round");
            if (d.Champions.Count(p => p.Value == champion.Value) > 1) errors.Add(at + ": " + champion.Value + " is the champion of two classes");
            if (shrines && !d.ChampionDecks.ContainsKey(champion.Value)) errors.Add(at + ": " + champion.Value + " has no championDecks entry");
        }
        if (shrines)
            foreach (var c in d.Classes)
                if (!d.Champions.ContainsKey(c.Class)) errors.Add("class " + c.Class + ": no champion");
        foreach (var deck in d.ChampionDecks)
        {
            string at = "champion deck " + deck.Key;
            var cd = deck.Value;
            if (d.ChampionClassOf(deck.Key) == null) errors.Add(at + ": not a champion");
            // Copy limits of the low draw: 2 of a card, 1 of a Legendary.
            int lowCopies = 0;
            foreach (var id in cd.LowPool.Distinct(StringComparer.Ordinal))
            {
                EngineCard card = null;
                try { card = Cards.FromId(id); } catch (Exception) { }
                lowCopies += card != null && card.Rarity == Rarity.LEGENDARY ? 1 : 2;
            }
            if (cd.LowPool.Distinct(StringComparer.Ordinal).Count() != cd.LowPool.Count) errors.Add(at + ": a low pool card is listed twice");
            foreach (var size in cd.LowSizes)
                if (size.Value <= 0 || size.Value > lowCopies) errors.Add(at + ": round " + size.Key + " size " + size.Value + " is not 1 to " + lowCopies + " (the low pool's copy limits)");
            foreach (var c in cd.Med.Concat(cd.High))
                if (c.Count <= 0) errors.Add(at + ": " + c.Id + " has count " + c.Count);
            foreach (var id in cd.Round5Only.Concat(cd.Round3Excluded))
                if (!cd.Med.Any(c => c.Id == id)) errors.Add(at + ": " + id + " is excluded from a round but not in the med list");
            int round3 = cd.Med.Where(c => !cd.Round5Only.Contains(c.Id) && !cd.Round3Excluded.Contains(c.Id)).Sum(c => cd.Round3Singles ? 1 : c.Count);
            if (cd.Round3Size < 0 || cd.Round3Size > round3) errors.Add(at + ": round-3 size " + cd.Round3Size + " is more than the " + round3 + " eligible copies");
            var ids = cd.LowPool.Concat(cd.Med.Select(c => c.Id)).Concat(cd.High.Select(c => c.Id)).ToList();
            foreach (var id in ids) Card(id, at, implemented: true);
            foreach (var id in ids.Distinct(StringComparer.Ordinal))
            {
                if (bossLifts.Contains(id)) continue;
                EngineCard card = null;
                try { card = Cards.FromId(id); } catch (Exception) { }
                if (card == null) continue;
                var verdict = DungeonRunAdmission.Classify(card, id, AdmitScope.Boss, null, true);
                if (!verdict.Admitted) errors.Add(at + ": " + id + " is not admitted for a boss (" + verdict.Reason + ") and not lifted");
            }
        }

        // The shrine offer: three shrines; after a loss the played, a random and the lost-to shrine.
        if (d.ShrineOffer != null)
        {
            const string at = "shrine offer";
            if (!shrines) errors.Add(at + ": the adventure has no shrines");
            if (d.ShrineOffer.Options != 3) errors.Add(at + ": " + d.ShrineOffer.Options + " options, not 3");
            if (d.ShrineOffer.AfterLoss.Count > 0 && d.ShrineOffer.AfterLoss.Count != d.ShrineOffer.Options)
                errors.Add(at + ": afterLoss has " + d.ShrineOffer.AfterLoss.Count + " entries, not " + d.ShrineOffer.Options);
            foreach (var e in d.ShrineOffer.AfterLoss)
                if (e != RetailAdventureData.OfferPlayed && e != RetailAdventureData.OfferRandom && e != RetailAdventureData.OfferLostTo)
                    errors.Add(at + ": unknown afterLoss entry " + e);
        }
        else if (shrines) errors.Add("shrine offer: a shrine adventure has no shrineOffer");

        // Encounter rulings: a "room" encounter's row must carry the engine's room rule, so its deck is never drawn or played.
        foreach (var rule in d.EncounterRules)
        {
            string at = "encounter rule " + rule.Key;
            if (!InAnyRound(rule.Key)) errors.Add(at + ": not an encounter of any round");
            else if (encounters.TryGetValue(rule.Key, out var boss) && rule.Value.Rule == RetailAdventureData.RuleRoom && !boss.HasFlag(DungeonRunEncounterData.Room))
                errors.Add(at + ": the encounter has no room flag, so its deck would be played");
            if (d.BossDecks.ContainsKey(rule.Key)) errors.Add(at + ": a room encounter has no restored deck to play");
        }

        // Boss drops: the encounter is in some round's pool, the card is implemented and client-known.
        foreach (var drop in d.BossDrops)
        {
            string at = "boss drop " + drop.Key;
            if (!InAnyRound(drop.Key)) errors.Add(at + ": not an encounter of any round");
            Card(drop.Value.Card, at, implemented: true);
        }

        // Admission lifts name engine cards.
        foreach (var lift in d.AdmissionLifts) Card(lift.Id, "admission lift (" + lift.Scope + ")");

        if (d.Restarts != null && d.Restarts.AlternateTimelinePerFight < 0) errors.Add("restarts: negative alternateTimelinePerFight");
        // Cannons: a class's start count and a Final Challenge hero card's are never negative and never fill the board.
        foreach (var c in d.Classes)
            if (c.StartCannons < 0 || c.StartCannons > 7) errors.Add("class " + c.Class + ": startCannons " + c.StartCannons + " is not 0-7");
        foreach (var h in d.FinalChallenge?.HeroCards ?? new List<RetailHeroCard>())
            if (h.Cannons < 0 || h.Cannons > 7) errors.Add("final challenge hero card " + h.Hero + ": cannons " + h.Cannons + " is not 0-7");

        // The Final Challenge: its own encounter (in no round), known hero, power, deck, passives and hero cards, a known gate.
        var fc = d.FinalChallenge;
        if (fc != null)
        {
            const string at = "final challenge";
            Encounter(fc.Encounter, at);
            if (InAnyRound(fc.Encounter)) errors.Add(at + ": " + fc.Encounter + " is also an encounter of a round");
            if (fc.ModeId == d.ModeId) errors.Add(at + ": mode " + fc.ModeId + " is the run's own mode");
            if (fc.Health <= 0) errors.Add(at + ": Health is not positive");
            if (fc.BossManaBonus < 0) errors.Add(at + ": negative boss mana bonus");
            if (fc.Gate != RetailAdventureData.GateAllClassesWon) errors.Add(at + ": unknown gate " + (fc.Gate ?? "(none)"));
            Card(fc.Hero, at + " hero");
            Card(fc.Power, at + " power", implemented: true);
            if (fc.Deck.Count == 0) errors.Add(at + ": empty deck");
            foreach (var id in fc.Deck) Card(id, at + " deck", implemented: true);
            foreach (var id in fc.OpeningPassives) Card(id, at + " opening passive");
            int k = 0;
            foreach (var h in fc.HeroCards)
            {
                string hat = at + " hero card " + k++;
                Card(h.Hero, hat, implemented: true);
                if (h.Deck.Count == 0) errors.Add(hat + ": empty deck");
                foreach (var id in h.Deck) Card(id, hat + " deck", implemented: true);
                foreach (var id in h.Passives) Card(id, hat + " passive");
            }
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

    /// <summary>
    /// The encounter's flags that a retail plan does not carry: persistent damage, a shrine variant (unless
    /// <paramref name="shrineAdventure"/>: a shrine adventure plays its champions from their championDecks with the round's
    /// shrine), a relay.
    /// </summary>
    internal static IEnumerable<string> UnsupportedFlags(DungeonRunBoss boss, bool shrineAdventure = false)
    {
        if (boss.HasFlag(DungeonRunEncounterData.PersistentDamage)) yield return "flag " + DungeonRunEncounterData.PersistentDamage;
        if (!shrineAdventure && (boss.Variants.Count > 0 || boss.HasFlag(DungeonRunEncounterData.ShrineFlag))) yield return "a shrine variant";
        if (boss.Relay.Count > 0 || boss.HasFlag(DungeonRunEncounterData.Relay)) yield return "a relay";
    }

    internal static bool IsSource(string value) =>
        value != null && (value.StartsWith("https://", StringComparison.Ordinal) || value.StartsWith("client ", StringComparison.Ordinal)
            || value.StartsWith("owner ", StringComparison.Ordinal));
}
