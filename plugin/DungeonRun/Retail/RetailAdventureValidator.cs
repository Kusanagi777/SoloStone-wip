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
            if (c.ClientPower != null && !clientKnows(c.ClientPower)) errors.Add(at + " power: client power " + c.ClientPower + " is not a card the client knows");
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
        bool InAnyRound(string id) => d.Rounds.Any(r => r.Pool.Contains(id) || r.ClassPools.Values.Any(p => p.Contains(id)))
            || d.Chapters.Any(c => c.Levels.Values.Any(l => l.Contains(id)));
        void Encounter(string id, string at)
        {
            // A retail-only row of the adventure ("extraEncounters") first, else the shared row (DungeonRunEncounterData).
            var boss = d.Encounter(id, shared);
            if (boss == null || boss.Provenance != d.EncounterProvenance)
            {
                errors.Add(at + ": " + id + " is not a " + d.Id + " encounter");
                return;
            }
            // Tombs of Terror carries persistent Health in its Plague Lords (plagueLords) and the relay in its finale (finale).
            bool plague = d.PlagueLords != null && d.PlagueLords.Encounters.Contains(id), finale = d.Finale != null && d.Finale.Encounter == id;
            foreach (string flag in UnsupportedFlags(boss, shrines, plague || finale, finale))
                errors.Add(at + ": " + id + " has " + flag + ", which the retail plan does not carry");
            Card(boss.HeroCard, at + " " + id + " hero");
        }
        foreach (var r in d.Rounds)
        {
            string at = "round " + r.Round;
            // A chapter adventure's rounds carry no pool: its chapters' levels do.
            if (r.Pool.Count == 0 && !d.HasChapters) errors.Add(at + ": empty pool");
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
                // A retail-only passive (the Heist's DALA_740, owner 2026-12-06) has no shared row: its run content is a passive
                // treasure and the admission table admits it for the player.
                bool retailOnly = DungeonRunContent.TryGet(t.Id, out var own) && own.Kind == RunContentKind.PassiveTreasure
                    && DungeonRunAdmission.RuleFor(t.Id)?.Admit == AdmitScope.Player;
                if (shared.FindTreasure(t.Id) == null && !retailOnly) errors.Add(at + ": not a treasure of the shared Dungeon Run data");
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
            // An adventure whose bucket pools are open (Tombs of Terror, Q9) has no buckets to count yet.
            if (d.Loot.Buckets != null && d.Buckets.Count == 0) break;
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

        ValidateChapterKeys(d, shared, errors, Card, Encounter, bossLifts, clientKnows);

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

    /// <summary>A chapter's rounds above this hold one encounter each (Chapter V's four finals).</summary>
    internal const int OpenRounds = 8;
    /// <summary>A class deck's size (the client DECK rows hold 10 cards; a Random deck is generated at that size).</summary>
    internal const int ClassDeckSize = 10;
    /// <summary>The tavern cards: 14 distinct, each costing 0 or 1 Gold (owner 2026-12-05 Q6).</summary>
    internal const int TavernCards = 14;
    /// <summary>
    /// The open owner questions an open value may name. None since the owner's third batch of answers (2026-12-07: Q1 the boss
    /// Health, Q4 Gorebite's Normal level-3 size, Q7 VIP Membership's Gold): every open value is an error.
    /// </summary>
    internal static readonly HashSet<string> OpenQuestions = new HashSet<string>(StringComparer.Ordinal);

    // The keys of a chapter adventure with a Heroic mode (RetailAdventureData.ParseChapterKeys). An adventure without them
    // gets no error from here.
    private static void ValidateChapterKeys(RetailAdventureData d, DungeonRunData shared, List<string> errors, Action<string, string, bool> card,
        Action<string, string> encounter, HashSet<string> bossLifts, Func<string, bool> clientKnows)
    {
        // A card a boss may hold: an implemented engine card the combined mode's table admits for a boss, or one this adventure lifts.
        var bossChecked = new HashSet<string>(StringComparer.Ordinal);
        void BossCard(string id, string at)
        {
            card(id, at, true);
            if (bossLifts.Contains(id) || !bossChecked.Add(id)) return;
            EngineCard c = null;
            try { c = Cards.FromId(id); } catch (Exception) { }
            if (c == null) return;
            var verdict = DungeonRunAdmission.Classify(c, id, AdmitScope.Boss, null, true);
            if (!verdict.Admitted) errors.Add(at + ": " + id + " is not admitted for a boss (" + verdict.Reason + ") and not lifted");
        }

        // A global rule the shared schedules admit (an anomaly or a twist), scripted when it acts in a match (a run-layer twist
        // such as DALA_830 The Finale is carried by the run, not by a match rule).
        bool GlobalRule(string id)
        {
            var rule = shared.Schedules?.Rule(id);
            return rule != null && rule.Admitted && (rule.Effect != DungeonRunGlobalRule.EffectMatch || DungeonRunGlobalRules.IsScripted(id));
        }

        // Per-mode save keys: ADVENTURE_DATA_SERVER_<x> / ADVENTURE_DATA_CLIENT_<x> with one suffix per mode, the Heroic's its own.
        string Suffix(int mode, string at)
        {
            string server = d.ServerKeyName(mode), client = d.ClientKeyName(mode);
            const string sp = "ADVENTURE_DATA_SERVER_", cp = "ADVENTURE_DATA_CLIENT_";
            if (!server.StartsWith(sp, StringComparison.Ordinal) || !client.StartsWith(cp, StringComparison.Ordinal)
                || server.Substring(sp.Length) != client.Substring(cp.Length))
            {
                errors.Add(at + ": save keys " + server + " / " + client + " are not one ADVENTURE_DATA_SERVER_ / _CLIENT_ pair");
                return null;
            }
            return server.Substring(sp.Length);
        }
        string normalSuffix = d.SaveKeys != null || d.Heroic != null ? Suffix(d.ModeId, "save keys of mode " + d.ModeId) : null;
        var h = d.Heroic;
        if (h != null)
        {
            const string at = "heroic";
            if (h.ModeId == d.ModeId) errors.Add(at + ": mode " + h.ModeId + " is the Normal mode's");
            if (h.AdventureDataId == d.AdventureDataId) errors.Add(at + ": AdventureData " + h.AdventureDataId + " is the Normal mode's");
            if (h.SaveKeys == null) errors.Add(at + ": no saveKeys of its own");
            else
            {
                string heroicSuffix = Suffix(h.ModeId, at + " save keys");
                if (heroicSuffix != null && heroicSuffix == normalSuffix) errors.Add(at + ": save keys equal the Normal mode's");
            }
            if (h.CardBack != null && h.CardBack.Id == d.Rewards?.CardBack?.Id) errors.Add(at + ": card back " + h.CardBack.Id + " is the Normal mode's");
            foreach (var bp in h.BossPowers)
            {
                if (!d.Chapters.Any(c => c.Levels.Values.Any(l => l.Contains(bp.Key)))) errors.Add(at + " boss power " + bp.Key + ": not an encounter of any chapter level");
                BossCard(bp.Value, at + " boss power " + bp.Key);
            }
        }

        // Chapters: numbered 1..n, each with levels 1..Rounds of distinct encounters of this adventure, the rounds above 8 one each.
        var levelBosses = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in d.Chapters)
        {
            string at = "chapter " + c.Chapter;
            if (c.Rounds < 1 || c.Rounds > d.Rounds.Count) errors.Add(at + ": " + c.Rounds + " rounds, not 1 to the data's " + d.Rounds.Count);
            if (!c.Levels.Keys.OrderBy(k => k).SequenceEqual(Enumerable.Range(1, Math.Max(c.Rounds, 0))))
                errors.Add(at + ": levels " + string.Join(",", c.Levels.Keys.OrderBy(k => k)) + " are not 1 to " + c.Rounds);
            card(c.Twist, at + " twist", false);
            if (!GlobalRule(c.Twist)) errors.Add(at + ": twist " + c.Twist + " is not an admitted global rule (scripted when it acts in a match)");
            foreach (var level in c.Levels.OrderBy(l => l.Key))
            {
                string lat = at + " level " + level.Key;
                if (level.Value.Count == 0) errors.Add(lat + ": empty pool");
                if (level.Value.Distinct(StringComparer.Ordinal).Count() != level.Value.Count) errors.Add(lat + ": a pool id is listed twice");
                if (level.Key > OpenRounds && level.Value.Count != 1) errors.Add(lat + ": " + level.Value.Count + " encounters, not the one final boss");
                foreach (var id in level.Value) { encounter(id, lat); levelBosses.Add(id); }
            }
            // Held bosses (Tombs of Terror: Jythiros, held out by the owner's ruling 2026-12-07 Q14): in none of the chapter's levels.
            foreach (var held in c.Held)
            {
                string hat = at + " held " + held.Boss;
                if (c.Levels.Values.Any(l => l.Contains(held.Boss))) errors.Add(hat + ": also in a level of the chapter");
                if (held.Levels.Count == 0 || held.Levels.Any(l => !c.Levels.ContainsKey(l))) errors.Add(hat + ": levels " + string.Join(",", held.Levels) + " are not levels of the chapter");
            }
            if (c.FinalBoss != null && (!c.Levels.TryGetValue(c.Rounds, out var last) || last.Count != 1 || last[0] != c.FinalBoss))
                errors.Add(at + ": final boss " + c.FinalBoss + " is not the one encounter of level " + c.Rounds);
            if (c.Gate != null)
            {
                if (c.GateChapters.Count == 0 || c.GateChapters.Any(n => n < 1 || n >= c.Chapter)) errors.Add(at + ": gate chapters " + string.Join(",", c.GateChapters) + " are not earlier chapters");
            }
            else if (c.GateChapters.Count > 0) errors.Add(at + ": gate chapters with no gate");
        }
        foreach (var held in d.Chapters.SelectMany(c => c.Held))
            if (levelBosses.Contains(held.Boss)) errors.Add("held " + held.Boss + ": also a boss of a chapter level");
        if (!d.Chapters.Select(c => c.Chapter).OrderBy(n => n).SequenceEqual(Enumerable.Range(1, d.Chapters.Count)))
            errors.Add("chapters: not numbered 1 to " + d.Chapters.Count);

        // Level decks: per boss of a level, both mode lists of admitted cards; a pool's sizes within its copies; sizes on its levels.
        string bolan = d.Bolan?.Encounter;
        foreach (var id in levelBosses.OrderBy(x => x, StringComparer.Ordinal))
            if (id != bolan && !d.LevelDecks.ContainsKey(id)) errors.Add("level deck " + id + ": missing for a boss of a chapter level");
        foreach (var ld in d.LevelDecks)
        {
            string at = "level deck " + ld.Key;
            if (!levelBosses.Contains(ld.Key)) errors.Add(at + ": not an encounter of any chapter level");
            var levels = new HashSet<int>(d.Chapters.SelectMany(c => c.Levels.Where(l => l.Value.Contains(ld.Key)).Select(l => l.Key)));
            foreach (var (list, mode) in new[] { (ld.Value.Normal, "Normal"), (ld.Value.Heroic, "Heroic") })
            {
                if (list.Count == 0) errors.Add(at + ": empty " + mode + " list");
                if (list.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != list.Count) errors.Add(at + ": a " + mode + " card is listed twice");
                foreach (var x in list)
                {
                    if (x.Count <= 0) errors.Add(at + ": " + mode + " " + x.Id + " has count " + x.Count);
                    BossCard(x.Id, at);
                }
                // A pool's copies: one of each card unless its count is listed; a pool shorter than a size may give up to 2 copies
                // of a non-Legendary and 1 of a Legendary, a listed count still the cap (owner 2026-12-06, chunk 1 O16).
                int copies = list.Sum(x => x.Count <= 0 ? 0 : RetailRun.PoolLimit(x, extended: true));
                // A pool with its own Heroic sizes ("heroicPoolSizes") is checked against them below, not against the Normal sizes.
                foreach (var size in mode == "Heroic" && ld.Value.HeroicPoolSizes.Count > 0 ? (IEnumerable<KeyValuePair<int, int>>)ld.Value.SizeOverrides : ld.Value.PoolSizes.Concat(ld.Value.SizeOverrides))
                    if (size.Value <= 0 || ld.Value.Kind == RetailAdventureData.DeckPool && size.Value > copies)
                        errors.Add(at + ": round " + size.Key + " size " + size.Value + " is not 1 to the " + copies + " copies of the " + mode + " pool");
            }
            if (ld.Value.Kind == RetailAdventureData.DeckList && ld.Value.PoolSizes.Count > 0) errors.Add(at + ": a list with pool sizes");
            // A level and mode whose size is an open value ("openSizes", Gorebite's Normal level 3) has its size once the owner rules.
            bool openSize(int round, bool heroic) => ld.Value.OpenSizes.Any(o => o.Round == round && o.Heroic == heroic);
            if (ld.Value.Kind == RetailAdventureData.DeckPool && !(ld.Value.PoolSizesOpen?.IsOpen ?? false))
                foreach (int round in levels.OrderBy(r => r))
                {
                    if (!ld.Value.PoolSizes.ContainsKey(round) && !ld.Value.SizeOverrides.ContainsKey(round) && !openSize(round, false))
                        errors.Add(at + ": a pool with no size for its level " + round);
                    if (ld.Value.HeroicPoolSizes.Count > 0 && !ld.Value.HeroicPoolSizes.ContainsKey(round) && !ld.Value.SizeOverrides.ContainsKey(round) && !openSize(round, true))
                        errors.Add(at + ": a pool with no Heroic size for its level " + round);
                }
            foreach (var os in ld.Value.OpenSizes)
            {
                var list = os.Heroic ? ld.Value.Heroic : ld.Value.Normal;
                if (ld.Value.Kind != RetailAdventureData.DeckPool) errors.Add(at + ": an open size on a list");
                else if (!levels.Contains(os.Round)) errors.Add(at + ": an open size for round " + os.Round + ", which is not one of its levels");
                else if (os.Size.Value is int v && (v <= 0 || v > list.Sum(x => x.Count <= 0 ? 0 : RetailRun.PoolLimit(x, extended: true))))
                    errors.Add(at + ": " + (os.Heroic ? "Heroic" : "Normal") + " round " + os.Round + " size " + v + " is not 1 to the copies of the pool");
            }
            foreach (var size in ld.Value.HeroicPoolSizes)
            {
                if (ld.Value.Kind != RetailAdventureData.DeckPool) errors.Add(at + ": Heroic pool sizes on a list");
                else if (!levels.Contains(size.Key)) errors.Add(at + ": a Heroic size for round " + size.Key + ", which is not one of its levels");
                else if (size.Value <= 0 || size.Value > ld.Value.Heroic.Sum(x => x.Count <= 0 ? 0 : RetailRun.PoolLimit(x, extended: true)))
                    errors.Add(at + ": Heroic round " + size.Key + " size " + size.Value + " is not 1 to the copies of the Heroic pool");
            }
            if (ld.Value.BelowLevelRemove != 0 || ld.Value.ListLevel != 0)
            {
                if (ld.Value.Kind != RetailAdventureData.DeckList) errors.Add(at + ": a list level on a pool");
                if (!levels.Contains(ld.Value.ListLevel) || ld.Value.BelowLevelRemove <= 0) errors.Add(at + ": list level " + ld.Value.ListLevel + " / remove " + ld.Value.BelowLevelRemove + " is not one of its levels and a positive count");
                if (ld.Value.BelowLevelRemove >= Math.Min(ld.Value.Normal.Sum(x => x.Count), ld.Value.Heroic.Sum(x => x.Count)))
                    errors.Add(at + ": removes more cards than a list holds");
            }
            if (ld.Value.PoolCopies != null && ld.Value.Kind != RetailAdventureData.DeckPool) errors.Add(at + ": pool copies on a list");
            foreach (int round in ld.Value.PoolSizes.Keys.Concat(ld.Value.SizeOverrides.Keys))
                if (!levels.Contains(round)) errors.Add(at + ": a size for round " + round + ", which is not one of its levels");
        }
        foreach (var size in d.LevelSizes)
            if (size.Key < 1 || size.Value <= 0) errors.Add("level sizes: round " + size.Key + " size " + size.Value);

        // Plague Lords and the finale: three phases each (phase 1's lists are the entry's own), their hero, power, Health cap, lists and extras.
        var plagueIds = new HashSet<string>(d.PlagueLords?.Encounters ?? new List<string>(), StringComparer.Ordinal);
        if (d.Finale != null) plagueIds.Add(d.Finale.Encounter);
        foreach (var ld in d.LevelDecks)
        {
            string at = "level deck " + ld.Key;
            var phases = ld.Value.Phases;
            if (!plagueIds.Contains(ld.Key))
            {
                if (phases.Count > 0) errors.Add(at + ": phases on an encounter that is no Plague Lord");
                continue;
            }
            if (!phases.Select(x => x.Phase).SequenceEqual(new[] { 1, 2, 3 })) { errors.Add(at + ": phases " + string.Join(",", phases.Select(x => x.Phase)) + ", not 1, 2, 3"); continue; }
            foreach (var ph in phases)
            {
                string pat = at + " phase " + ph.Phase;
                var band = d.PlagueLords?.Phases.FirstOrDefault(b => b.Phase == ph.Phase);
                if (band == null) errors.Add(pat + ": no Health band");
                else if (ph.Health != band.To) errors.Add(pat + ": Health " + ph.Health + " is not the band's cap " + band.To);
                card(ph.Hero, pat + " hero", false);
                BossCard(ph.Power, pat + " power");
                if (ph.HeroicPower != null) BossCard(ph.HeroicPower, pat + " Heroic power");
                if (ph.Phase == 1)
                {
                    if (ph.Normal.Count != 0 || ph.Heroic.Count != 0 || ph.NormalExtras.Count != 0 || ph.HeroicExtras.Count != 0) errors.Add(pat + ": phase 1 carries lists (they are the entry's own)");
                    continue;
                }
                if (ph.Normal.Count == 0 || ph.Heroic.Count == 0) errors.Add(pat + ": an empty list");
                foreach (var (list, mode) in new[] { (ph.Normal, "Normal"), (ph.Heroic, "Heroic") })
                {
                    if (list.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != list.Count) errors.Add(pat + ": a " + mode + " card is listed twice");
                    foreach (var x in list)
                    {
                        if (x.Count <= 0) errors.Add(pat + ": " + mode + " " + x.Id + " has count " + x.Count);
                        BossCard(x.Id, pat);
                    }
                }
                foreach (var id in ph.NormalExtras.Concat(ph.HeroicExtras)) BossCard(id, pat + " extra");
                if (ph.DrawTo < 0 || ph.DrawTo > 10) errors.Add(pat + ": draw to " + ph.DrawTo);
            }
        }
        if (d.PlagueLords != null)
        {
            const string at = "plague lords";
            var pl = d.PlagueLords;
            foreach (var id in pl.Encounters)
                if (!levelBosses.Contains(id)) errors.Add(at + ": " + id + " is not an encounter of any chapter level");
            if (pl.Encounters.Distinct(StringComparer.Ordinal).Count() != pl.Encounters.Count) errors.Add(at + ": an encounter is listed twice");
            if (pl.NormalStart <= 0) errors.Add(at + ": normal start " + pl.NormalStart);
            var bands = pl.Phases.OrderBy(b => b.Phase).ToList();
            if (!bands.Select(b => b.Phase).SequenceEqual(new[] { 1, 2, 3 })) errors.Add(at + ": phase bands " + string.Join(",", bands.Select(b => b.Phase)) + ", not 1, 2, 3");
            else
            {
                if (bands[0].To != pl.NormalStart || bands[0].From != bands[1].To + 1 || bands[1].From != bands[2].To + 1 || bands[2].From != 1)
                    errors.Add(at + ": the phase bands do not cover 1 to " + pl.NormalStart + " in order");
                if (bands.Any(b => b.From > b.To)) errors.Add(at + ": a phase band is empty");
            }
            if (pl.HeroicStart.Value.HasValue && pl.HeroicStart.Value.Value <= 0) errors.Add(at + ": heroic start " + pl.HeroicStart.Value);
        }
        if (d.Finale != null)
        {
            const string at = "finale";
            var f = d.Finale;
            if (!levelBosses.Contains(f.Encounter)) errors.Add(at + ": " + f.Encounter + " is not an encounter of any chapter level");
            if (f.ExplorerHealth <= 0) errors.Add(at + ": explorer Health " + f.ExplorerHealth);
            foreach (var cls in d.Classes)
            {
                if (!f.RelayDecks.ContainsKey(cls.Class) || !f.RelayDeckCards.TryGetValue(cls.Class, out var cards)) { errors.Add(at + ": no relay deck for " + cls.Class); continue; }
                if (cards.Count != 30) errors.Add(at + ": relay deck of " + cls.Class + " holds " + cards.Count + " cards, not 30");
                foreach (var id in cards) card(id, at + " relay deck " + cls.Class, true);
            }
            foreach (var key in f.RelayDecks.Keys.Concat(f.RelayDeckCards.Keys)) if (d.FindClass(key) == null) errors.Add(at + ": relay deck of " + key + ", which is not a class of the adventure");
            foreach (var id in f.LossSources) card(id, at + " loss source", false);
            if (f.LossSources.Count == 0) errors.Add(at + ": no loss source");
        }

        // Explorers' signature treasures: six per explorer on sorts 0-5, a known condition each, an Sr card only on the first run-wins entry.
        foreach (var cls in d.Classes.Where(x => x.Signatures.Count > 0))
        {
            string at = "class " + cls.Class + " signatures";
            if (cls.Signatures.Count != 6) errors.Add(at + ": " + cls.Signatures.Count + " treasures, not 6");
            if (!cls.Signatures.Select(x => x.Sort).OrderBy(x => x).SequenceEqual(Enumerable.Range(0, cls.Signatures.Count))) errors.Add(at + ": sorts are not 0 to " + (cls.Signatures.Count - 1));
            if (cls.Signatures.Select(x => x.Card).Distinct(StringComparer.Ordinal).Count() != cls.Signatures.Count) errors.Add(at + ": a card is listed twice");
            foreach (var sig in cls.Signatures)
            {
                string sat = at + " " + sig.Card;
                card(sig.Card, sat, true);
                if (sig.Upgrade != null) card(sig.Upgrade, sat + " upgrade", true);
                if (!RetailAdventureData.SigConditions.Contains(sig.Condition)) errors.Add(sat + ": unknown condition " + (sig.Condition ?? "(none)"));
                else if (sig.Condition != RetailAdventureData.SigFree && (sig.Subkey <= 0 || sig.Value <= 0)) errors.Add(sat + ": no subkey or value");
                if (sig.Upgrade != null && (sig.Condition != RetailAdventureData.SigRunWins || sig.Value != 1 || sig.UpgradeSubkey <= 0 || sig.UpgradeValue <= 0))
                    errors.Add(sat + ": an upgrade on something other than the run-wins-1 entry, or with no subkey or count");
                if (sig.Upgrade == null && (sig.UpgradeSubkey != 0 || sig.UpgradeValue != 0)) errors.Add(sat + ": upgrade fields with no upgrade");
            }
            if (cls.Signatures.Count(x => x.Upgrade != null) != 1) errors.Add(at + ": not one upgraded treasure");
        }

        // Open values: the id is one of the rulings' open questions, and the value is still null.
        foreach (var open in d.Open)
            if (!OpenQuestions.Contains(open.Value)) errors.Add("open value " + open.Key + ": " + open.Value + " is not an open question of the rulings");
        foreach (var path in d.OpenFilled) errors.Add("open value " + path + ": still marked open but has a value");

        // Class decks and powers: a deck of 10 implemented cards or a shared generator's; a power opened by a counter of the data.
        var subkeys = new HashSet<int>();
        foreach (var cls in d.Classes)
        {
            string at = "class " + cls.Class;
            foreach (var deck in cls.Decks)
            {
                string dat = at + " deck " + deck.DeckId;
                if (deck.GeneratorValue != null && deck.Generator == null)
                {
                    // An open generator (the Random deck, Q6): no cards and no generator yet.
                    if (deck.Cards.Count != 0) errors.Add(dat + ": an open generator lists cards");
                }
                else if (deck.Generator != null)
                {
                    if (deck.Cards.Count != 0) errors.Add(dat + ": a generated deck lists cards");
                    var g = shared.FindDeck(deck.Generator);
                    if (g == null || !g.IsGenerated) errors.Add(dat + ": generator " + deck.Generator + " is not a generated deck of the shared data");
                    else if (deck.GeneratorNeutral)
                    {
                        // The neutral group (owner A6) is the generator's last: it deals the rest of the starter after the classes' shares.
                        var gRow = shared.FindClass(g.Class) ?? shared.FindClass(cls.Class);
                        int groups = (g.Generator == DungeonRunStarterDeck.GeneratorRandomDual ? gRow?.ClassSet.Count ?? 1 : 1) + 1;
                        int need = shared.Rules.StarterSize - (groups - 1) * (shared.Rules.StarterSize / groups);
                        int have = gRow == null ? 0 : DungeonRunValidator.GeneratorPool(shared, gRow, "NEUTRAL").Count;
                        if (have < need) errors.Add(dat + ": generator " + deck.Generator + " has " + have + " neutral cards, needs " + need);
                    }
                }
                else
                {
                    if (deck.Cards.Count != ClassDeckSize) errors.Add(dat + ": " + deck.Cards.Count + " cards, not " + ClassDeckSize);
                    foreach (var id in deck.Cards) card(id, dat, true);
                }
                if (deck.BossWins < 0) errors.Add(dat + ": negative bossWins");
            }
            if (cls.Decks.Select(x => x.DeckId).Distinct().Count() != cls.Decks.Count) errors.Add(at + ": a deck listed twice");
            if (cls.Decks.Count > 0 && !cls.Decks.OrderBy(x => x.Sort).First().Cards.SequenceEqual(cls.Starter))
                errors.Add(at + ": the starter is not the first deck's cards");
            foreach (var power in cls.Powers)
            {
                string pat = at + " power " + power.Power;
                card(power.Power, pat, true);
                if (power.ClientPower != null && !clientKnows(power.ClientPower)) errors.Add(pat + ": client power " + power.ClientPower + " is not a card the client knows");
                if (power.Subkey == 0) continue;
                if (!subkeys.Add(power.Subkey)) errors.Add(pat + ": subkey " + power.Subkey + " is another power's");
                if (power.Counter == null || !d.Counters.ContainsKey(power.Counter)) errors.Add(pat + ": counter " + (power.Counter ?? "(none)") + " is not a key of counters");
                if (power.Value <= 0) errors.Add(pat + ": value " + power.Value + " is not positive");
            }
            if (cls.Powers.Count > 0 && !cls.Powers.Any(p => p.Power == cls.Power && p.Subkey == 0)) errors.Add(at + ": the class power is not a free power choice");
        }
        foreach (var counter in d.Counters)
            if (string.IsNullOrEmpty(counter.Value.Reading)) errors.Add("counter " + counter.Key + ": no reading");

        // Anomaly mode: distinct scripted global rules, the default among them.
        if (d.Anomaly != null)
        {
            const string at = "anomaly";
            if (d.Anomaly.Pool.Count == 0) errors.Add(at + ": empty pool");
            if (d.Anomaly.Pool.Distinct(StringComparer.Ordinal).Count() != d.Anomaly.Pool.Count) errors.Add(at + ": an id is listed twice");
            foreach (var id in d.Anomaly.Pool)
            {
                card(id, at, false);
                if (!GlobalRule(id)) errors.Add(at + ": " + id + " is not an admitted global rule (scripted when it acts in a match)");
            }
            if (!d.Anomaly.Pool.Contains(d.Anomaly.Default)) errors.Add(at + ": the default " + d.Anomaly.Default + " is not in the pool");
            foreach (int mode in d.Anomaly.Modes)
                if (mode != d.ModeId && !d.IsHeroicMode(mode)) errors.Add(at + ": mode " + mode + " is not a mode of the adventure");
        }

        // The tavern: 14 distinct cards at cost 0 or 1, known heroes, Bartendotron's chance.
        var t = d.Tavern;
        if (t != null)
        {
            const string at = "tavern";
            // The Heist's tavern holds 14 cards; a tavern with a VIP form (Tombs of Terror) lists its own count.
            if (t.Vip == null && t.Cards.Count != TavernCards) errors.Add(at + ": " + t.Cards.Count + " cards, not " + TavernCards);
            var allTavern = t.Cards.Concat(t.Vip?.Cards ?? new List<RetailTavernCard>()).ToList();
            if (allTavern.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != allTavern.Count) errors.Add(at + ": a card is listed twice");
            foreach (var x in allTavern)
            {
                card(x.Id, at + " card", false);
                if (x.Cost < 0 || x.Cost > t.MaxCost) errors.Add(at + ": " + x.Id + " costs " + x.Cost + ", not " + (t.MaxCost == 1 ? "0 or 1" : "0 to " + t.MaxCost));
                if (x.Edit != null && x.Edit.Length == 0) errors.Add(at + ": " + x.Id + " has an empty edit");
            }
            foreach (var pair in t.DiscoverPools)
                if (!allTavern.Any(x => x.Id == pair.Key)) errors.Add(at + ": a Discover pool for " + pair.Key + ", which is not a tavern card");
            foreach (int g in t.GoldByVisit)
                if (g <= 0) errors.Add(at + ": gold of a visit " + g);
            if (t.GoldByVisit.Count > 0 && t.GoldByVisit.Count != t.AfterRounds.Count) errors.Add(at + ": gold for " + t.GoldByVisit.Count + " visits, " + t.AfterRounds.Count + " visits");
            if (t.Vip != null)
            {
                card(t.Vip.Passive, at + " VIP passive", false);
                if (t.Vip.Cards.Count == 0) errors.Add(at + ": a VIP tavern with no cards");
                if (t.Vip.PlayerBoard <= 0 || t.Vip.HostBoard <= 0 || t.Vip.PlayerBoard > 7 || t.Vip.HostBoard > 7 || t.Vip.Hand <= 0) errors.Add(at + ": VIP boards or hand out of range");
                // The VIP Gold: one value (an open one while unruled) or one per visit.
                if (t.Vip.Gold == null && t.Vip.GoldByVisit.Count == 0) errors.Add(at + ": a VIP tavern with no Gold");
                if (t.Vip.GoldByVisit.Any(g => g <= 0)) errors.Add(at + ": VIP gold of a visit " + string.Join(",", t.Vip.GoldByVisit));
                if (t.Vip.GoldByVisit.Count > 0 && t.Vip.GoldByVisit.Count != t.AfterRounds.Count) errors.Add(at + ": VIP gold for " + t.Vip.GoldByVisit.Count + " visits, " + t.AfterRounds.Count + " visits");
            }
            if (t.HouseSpecial != null)
            {
                var hs = t.HouseSpecial;
                card(hs.Card, at + " House Special", false);
                if (hs.Decks.Count != 4) errors.Add(at + ": House Special has " + hs.Decks.Count + " decks, not 4");
                foreach (var id in hs.Decks.SelectMany(x => x)) card(id, at + " House Special deck", false);
                foreach (var k in hs.Keep) if (k != RetailAdventureData.KeepTwist && k != RetailAdventureData.KeepPassive) errors.Add(at + ": House Special keeps " + k);
                if (hs.Decks.Any(x => x.Count == 0)) errors.Add(at + ": an empty House Special deck");
                if (hs.Choice?.Value != null && hs.Choice.Value != RetailAdventureData.HouseSpecialUniform) errors.Add(at + ": House Special's choice " + hs.Choice.Value + " is not \"" + RetailAdventureData.HouseSpecialUniform + "\"");
            }
            foreach (int round in t.AfterRounds)
                if (round < 1 || round >= d.Rounds.Count) errors.Add(at + ": after round " + round + ", which is not between two rounds");
            // An open deal (Q7) holds the hand size back.
            if (t.Gold <= 0 || (t.Hand <= 0 && t.Deal == null) || t.PlayerBoard <= 0 || t.HostBoard <= 0 || t.PlayerBoard > 7 || t.HostBoard > 7)
                errors.Add(at + ": gold, hand or a board is not a positive count of at most 7 minions");
            foreach (var host in new[] { t.Bob, t.Bartendotron })
                if (host != null) card(host.Hero, at + " host", false);
            if (t.Bartendotron != null && t.Bartendotron.ChanceDenominator == 0) errors.Add(at + ": Bartendotron has no chance");
        }

        // Bolan: an encounter of a chapter level, quests of known cards, rewards from a treasure pool.
        var b = d.Bolan;
        if (b != null)
        {
            const string at = "bolan";
            if (!levelBosses.Contains(b.Encounter)) errors.Add(at + ": " + b.Encounter + " is not an encounter of any chapter level");
            if (b.Quests.Count == 0) errors.Add(at + ": no quests");
            foreach (var q in b.Quests)
            {
                string qat = at + " quest " + q.Enchantment;
                card(q.Enchantment, qat, false);
                if (q.Schedule.Count == 0) errors.Add(qat + ": no summons");
                foreach (var step in q.Schedule)
                {
                    if (step.Card != null) card(step.Card, qat, true);
                    if (step.Turn < 1 || step.Count < 1) errors.Add(qat + ": a summon on turn " + step.Turn + " of " + step.Count);
                }
                var summoned = new HashSet<string>(q.Schedule.Where(x => x.Card != null).Select(x => x.Card), StringComparer.Ordinal);
                foreach (var id in q.Escort == null ? q.KillAll : q.KillAll.Concat(new[] { q.Escort }))
                    if (!summoned.Contains(id)) errors.Add(qat + ": " + id + " is never summoned");
                if (q.KillAll.Count == 0 && q.Escort == null) errors.Add(qat + ": no completion");
                if (q.Escort != null && q.SurviveUntilPlayerTurn <= 0) errors.Add(qat + ": an escort with no turn to survive until");
            }
            var treasures = new HashSet<string>(d.TreasurePools.Values.SelectMany(p => p).Select(x => x.Id), StringComparer.Ordinal);
            foreach (var id in b.Rewards)
                if (!treasures.Contains(id)) errors.Add(at + ": reward " + id + " is not in a treasure pool");
            if (b.Rewards.Distinct(StringComparer.Ordinal).Count() != b.Rewards.Count) errors.Add(at + ": a reward is listed twice");
            if (b.RewardOptions < 1 || b.RewardOptions > b.Rewards.Count) errors.Add(at + ": " + b.RewardOptions + " options of " + b.Rewards.Count + " rewards");
        }

        // Owed golden cards: known cards.
        foreach (var owed in d.Rewards?.Owed ?? new List<RetailOwedReward>())
            if (owed.Card != null) card(owed.Card, "owed reward " + owed.Id, false);

        // Retail-only encounters: this adventure's provenance, no shared row of the same id, known hero and power.
        foreach (var boss in d.ExtraEncounters)
        {
            string at = "extra encounter " + boss.Id;
            if (boss.Provenance != d.EncounterProvenance) errors.Add(at + ": provenance " + boss.Provenance + ", not " + d.EncounterProvenance);
            if (shared.Bosses.Any(x => x.Id == boss.Id)) errors.Add(at + ": the shared data has a row of that id");
            card(boss.HeroCard, at + " hero", false);
            card(boss.Power, at + " power", false);
        }
    }

    /// <summary>
    /// The encounter's flags that a retail plan does not carry: persistent damage (unless <paramref name="allowPersistentDamage"/>: a
    /// Plague Lord), a shrine variant (unless <paramref name="shrineAdventure"/>: a shrine adventure plays its champions from their
    /// championDecks with the round's shrine), a relay (unless <paramref name="allowRelay"/>: the finale).
    /// </summary>
    internal static IEnumerable<string> UnsupportedFlags(DungeonRunBoss boss, bool shrineAdventure = false, bool allowPersistentDamage = false, bool allowRelay = false)
    {
        if (!allowPersistentDamage && boss.HasFlag(DungeonRunEncounterData.PersistentDamage)) yield return "flag " + DungeonRunEncounterData.PersistentDamage;
        if (!shrineAdventure && (boss.Variants.Count > 0 || boss.HasFlag(DungeonRunEncounterData.ShrineFlag))) yield return "a shrine variant";
        if (!allowRelay && (boss.Relay.Count > 0 || boss.HasFlag(DungeonRunEncounterData.Relay))) yield return "a relay";
    }

    internal static bool IsSource(string value) =>
        value != null && (value.StartsWith("https://", StringComparison.Ordinal) || value.StartsWith("client ", StringComparison.Ordinal)
            || value.StartsWith("owner ", StringComparison.Ordinal));
}
