using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;

// Bob's tavern as a match (owner 2026-12-16: the Fan-made tavern on the game's own screens). An act run's open tavern node is
// played as the engine's tavern match (RunMatchPlan.Tavern, the retail Heist's and Tombs' visit): Bob and his four minions, the
// run player's four deck minions, the offered tavern cards in hand and the visit's Gold as Mana Crystals; End Turn leaves. What
// the visit's cards did comes back as the match result and is applied to the run deck, then the node is left as Leave tavern
// does. The menu's tavern (DungeonRunTavernNode) stays for a visit already started there (a purchase made) and as the fallback.
internal sealed partial class DungeonRun
{
    /// <summary>The tavern host the match shows (DALA_BOSS_99h Bartender Bob) and his Health on the playmat.</summary>
    internal const string TavernHostCard = "DALA_BOSS_99h";
    internal const int TavernHostHealth = 40;
    /// <summary>The client mission a tavern visit reports (DAL map §G.2: DALA_TAVERN builds the client's DALA_Tavern, no end screen).</summary>
    internal const int TavernMission = 3236;

    /// <summary>Whether the run's open tavern can be played as a match: a fresh visit (nothing bought, nothing pending) with offers.</summary>
    internal bool TavernMatchReady(DungeonRunState state) =>
        state != null && state.Phase == DungeonRunPhase.Tavern && state.Tavern != null && Data.Tavern != null
        && state.Tavern.Pending == null && (state.Tavern.Bought == null || state.Tavern.Bought.Count == 0) && state.Tavern.Offers.Count > 0
        && state.Tavern.Offers.All(MatchTavernCard);

    // The tavern cards the engine's tavern match plays (the Heist's DALA_901-914, the Tombs' ULDA_6xx, ULDA_911 / 912 and ULDA_038);
    // a Wild-only option (wildPack, metaShipment, eraSwap) has no such card, and its visit stays on the menu.
    private static readonly HashSet<string> MatchTavernCards = new HashSet<string>(StringComparer.Ordinal)
    {
        "DALA_901", "DALA_902", "DALA_903", "DALA_904", "DALA_905", "DALA_906", "DALA_907", "DALA_908", "DALA_909", "DALA_910",
        "DALA_911", "DALA_912", "DALA_913", "DALA_914", "ULDA_601", "ULDA_602", "ULDA_603", "ULDA_604", "ULDA_605", "ULDA_606",
        "ULDA_608", "ULDA_911", "ULDA_912", "ULDA_038", "ULDA_019",
    };
    internal static bool MatchTavernCard(string id) => id != null && MatchTavernCards.Contains(id);

    /// <summary>A tavern match is under way: the run is in a match with its tavern node still open.</summary>
    internal static bool InTavernMatch(DungeonRunState state) => state != null && state.Phase == DungeonRunPhase.InMatch && state.Tavern != null;

    /// <summary>The tavern host as a boss row, for the match's opponent pilot and names.</summary>
    internal static DungeonRunBoss TavernHost()
    {
        string name;
        try { name = Cards.FromId(TavernHostCard)?.Name; } catch (Exception) { name = null; }
        return new DungeonRunBoss { Id = "tavern_" + TavernHostCard, Name = name ?? "Bartender Bob", HeroCard = TavernHostCard, Archetype = "control", Provenance = "DALA" };
    }

    /// <summary>The open tavern node's visit as a match plan (<see cref="TavernMatchReady"/> must hold).</summary>
    internal RunMatchPlan BuildTavernPlan(DungeonRunState state)
    {
        if (!TavernMatchReady(state)) throw new InvalidOperationException("No fresh tavern visit is open.");
        var t = state.Tavern;
        var cls = RunClass(state);
        var slots = t.Friendly.Select(uid => state.Cards.FindIndex(c => c.Uid == uid)).Where(i => i >= 0).ToList();
        var pools = new Dictionary<string, IList<string>>(StringComparer.Ordinal)
        {
            [RunTavern.PoolMinion] = DungeonRunTavernNode.DiscoverPool(this, state, "minion"),
            [RunTavern.PoolSpell] = DungeonRunTavernNode.DiscoverPool(this, state, "spell"),
            [RunTavern.PoolWeapon] = DungeonRunTavernNode.DiscoverPool(this, state, "anyClassWeapon"),
        };
        return new RunMatchPlan
        {
            PlayerHero = Cards.FromId(cls.HeroCard),
            PlayerHeroPowerId = DungeonRunSetup.PlanPower(PlayerPower(state), state.Treasures),
            PlayerDeck = state.Deck.Select(Cards.FromId).ToList(),
            PlayerDeckSlots = DungeonRunDeck.PlanSlots(state),
            ExcludedGenerated = DungeonRunAdmission.GeneratedRejects(state.IsCatalogRun),
            ExcludedGeneratedBoss = DungeonRunAdmission.GeneratedRejectsBoss(state.IsCatalogRun),
            CombinedPools = state.Ruleset == DungeonRunRuleset.Wild,
            PlayerGeneratedSecrets = state.IsCatalogRun,
            NoCoin = true,
            Tavern = new RunTavern
            {
                Host = Cards.FromId(TavernHostCard),
                HostMinions = t.Bob.Select(Cards.FromId).ToList(),
                PlayerSlots = slots,
                Hand = t.Offers.Select(id => Cards.FromId(id)).ToList(),
                Gold = t.Gold,
                QuietHost = true,
                HostPool = DungeonRunTavernNode.BobPool(this, state),
                LegendaryPool = DungeonRunTavernNode.DiscoverPool(this, state, "legendaryMinion"),
                HostBoardSize = Data.Tavern.BobBoard,
                PlayerBoardSize = Data.Tavern.FriendlyBoard,
                PowerOptions = RetrainPowers(state),
                DiscoverPools = pools,
                // ULDA_019 Pack Mule's "starter cards": the run deck slots dealt from a starter record (EncounterRules.TavernPackMule).
                StarterSlots = Enumerable.Range(0, state.Cards.Count).Where(i => state.Cards[i].Origin == DungeonRunDeck.OriginStarter).ToList(),
            },
        };
    }

    /// <summary>The tavern match begins (once it is staged): the run is in a match, its tavern node kept for the outcome.</summary>
    internal void BeginTavernMatch(DungeonRunState state)
    {
        if (!TavernMatchReady(state)) throw new InvalidOperationException("No fresh tavern visit is open.");
        state.Phase = DungeonRunPhase.InMatch;
    }

    /// <summary>
    /// A tavern match's outcome: a fault (the visit never ended) reopens the tavern as it was; any other end applies what the visit's
    /// cards did (the deck edits, enchantments and opening flags, Good Food's Health, Explorer Retraining's power, Tea Time's bonus)
    /// and leaves the node. Returns the parts that were refused.
    /// </summary>
    internal List<string> RecordTavernMatch(DungeonRunState state, DungeonRunOutcome outcome, RunMatchResult result)
    {
        var notes = new List<string>();
        if (!InTavernMatch(state)) throw new InvalidOperationException("No tavern match is in progress.");
        state.Phase = DungeonRunPhase.Tavern;
        if (outcome == DungeonRunOutcome.Fault) return notes;
        if (result != null && !result.IsEmpty)
        {
            var deckEdits = new List<RunDeckEdit>();
            foreach (var e in result.Edits)
            {
                if (e.Op == RunEdit.OpPower)
                {
                    if (!RepickPower(state, e.CardId))
                    {
                        // A power the run's retrain list does not hold (a scripted power the match offered): kept as an override.
                        string refused = PowerOverrideError(e.CardId);
                        if (refused == null) state.PowerOverride = e.CardId; else notes.Add("tavern power refused: " + refused);
                    }
                }
                else if (e.Op == RunEdit.OpNextFight)
                {
                    if (e.TryNextFight(out int mana, out int draws)) state.NextFight = new DungeonRunNextFight { Mana = mana, Draws = draws };
                }
                else if (e.Op == RunEdit.OpReplaceDeck) notes.Add("tavern edit refused: House Special is not part of this tavern");
                else deckEdits.Add(new RunDeckEdit { Op = e.Op, SlotIndex = e.SlotIndex, NewId = e.CardId });
            }
            if (deckEdits.Count > 0)
            {
                var skipped = new List<string>();
                var applied = DungeonRunDeck.ApplyTavernEdits(this, state, deckEdits, skipped);
                if (!applied.Ok) notes.Add("tavern edits refused: " + applied);
                foreach (string skip in skipped) notes.Add("tavern edit skipped: " + skip);
            }
            if (result.HealthBonus != 0) state.HealthBonus += result.HealthBonus;
            if (result.PowerOverride != null)
            {
                string refused = PowerOverrideError(result.PowerOverride);
                if (refused == null) state.PowerOverride = result.PowerOverride; else notes.Add("power override refused: " + refused);
            }
        }
        state.Tavern = null;
        Advance(state);
        return notes;
    }
}
