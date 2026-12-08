using System.Xml.Serialization;

// W0.7: Wild has its own rank (WildLadderState, fresh start) and its own hidden Casual rating. A Wild match never moves the
// Standard ladder, the Standard Casual rating or a Standard receipt; rewards, class XP and win portraits count it as they count
// a Standard match (C7). Owner answer W0-2: a rank tier's reward is paid once across Standard and Wild.
internal static class WildLadderChecks
{
    const string Wild = LocalProfile.WildDeckFormat;
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static LocalProfileData Read(string path) { using var s = File.OpenRead(path); return (LocalProfileData)new XmlSerializer(typeof(LocalProfileData)).Deserialize(s); }
    static string Xml<T>(T value) { using var w = new StringWriter(); new XmlSerializer(typeof(T)).Serialize(w, value); return w.ToString(); }
    static bool SameLadder(LadderPosition a, LadderPosition b) => a.StarIndex == b.StarIndex && a.BestStarIndex == b.BestStarIndex
        && a.Multiplier == b.Multiplier && a.StreakWins == b.StreakWins && a.PlacementGames == b.PlacementGames && a.Rating == b.Rating
        && a.LegendReached == b.LegendReached;

    // deck "mage" is a Standard starter; a Wild ranked match is the Wild queue (armed), Casual plays a saved deck's format.
    static LocalMatchRecord Play(LocalProfile p, string result, bool wildQueue, string deck = "mage", bool casual = false)
    {
        if (wildQueue) p.ArmWildQueue();
        LocalMatchRecord match;
        try { match = p.Begin(deck, "priest", p.History.Count, "npc.g.0001", "priest", 1450, casual ? CasualRules.Mode : null); }
        finally { p.DisarmDebugScenario(); }
        var facts = result == "Lost" ? new LocalRewardFacts { ActiveTurns = 3, PlayMilliseconds = 180000 } : null;
        var settled = p.Settle(match.Id, result, 10, false, facts);
        p.AcknowledgeRewardPresentation(match.Id);
        return settled;
    }

    // W0.9: the Wild ladder checks an unrated placement opponent as the Standard ladder does.
    static void WildUnratedPlacement(string root)
    {
        string path = Path.Combine(root, "wild-unrated.xml");
        using (var p = new LocalProfile(path))
            for (int i = 0; i < 3; i++)
            {
                if (i == 0)
                {
                    // A rated first game against a world placement opponent starts the Wild placement rating.
                    p.ArmWildQueue();
                    LocalMatchRecord rated;
                    try { rated = p.BeginLaunch("mage", "npc-arena-0001", p.History.Count, "npc.g.0001", "npc-arena-0001", 1300, null, null, _ => { },
                        new LocalPlacementOpponent { NpcId = "npc.g.0001", DeckId = "npc-arena-0001", Rating = 1350 }); }
                    finally { p.DisarmDebugScenario(); }
                    p.Settle(rated.Id, "Won", 10, false);
                    p.AcknowledgeRewardPresentation(rated.Id);
                    continue;
                }
                p.ArmWildQueue();
                LocalMatchRecord match;
                try { match = p.Begin("mage", "priest", p.History.Count); }
                finally { p.DisarmDebugScenario(); }
                p.Settle(match.Id, i == 1 ? "Lost" : "Won", 10, false, new LocalRewardFacts { ActiveTurns = 3, PlayMilliseconds = 180000 });
                p.AcknowledgeRewardPresentation(match.Id);
            }
        var data = Read(path);
        var row = data.Matches.FirstOrDefault(m => m.Format == Wild && m.Ladder != null && m.PlacementOpponent != null && m.PlacementOpponent.NpcId == null);
        Check(row != null, "fixture: a Wild placement match against an unrated opponent: "
            + string.Join(",", data.Matches.Select(m => m.Format + ":" + (m.PlacementOpponent == null ? "-" : m.PlacementOpponent.NpcId ?? "unrated"))));
        using (var p = new LocalProfile(path)) Check(p.RankedHistoryFor(Wild).Count == 3, "unrated Wild placement matches load");
        row.PlacementOpponent.Rating += 100;
        using (var file = File.Create(path)) new XmlSerializer(typeof(LocalProfileData)).Serialize(file, data);
        string messages = "";
        try { using var p = new LocalProfile(path); }
        catch (Exception error) { for (var e = error; e != null; e = e.InnerException) messages += e.Message + " | "; }
        Check(messages.Contains("Invalid unrated placement opponent."), "WildUnratedPlacement: a forged unrated rating is refused: " + messages);
    }

    internal static void Run(string root)
    {
        // WildLadderSeparate: three Wild ranked wins move only the Wild stars.
        string path = Path.Combine(root, "wild-ladder.xml");
        using (var p = new LocalProfile(path))
        {
            Play(p, "Won", false);
            Play(p, "Lost", false);
            var standard = p.Ladder;
            double casualRating = p.CasualRating;
            string standardReceipts = Xml(p.RankedHistory.Select(m => m.Ladder).ToArray());
            Check(SameLadder(p.LadderFor(Wild), LadderRules.Fresh()) && Read(path).WildLadderState == null, "the Wild ladder starts fresh");
            var wins = Enumerable.Range(0, 3).Select(_ => Play(p, "Won", true)).ToArray();
            Check(wins.All(m => m.Format == Wild && m.Ladder != null && m.Casual == null), "Wild ranked wins carry Wild ladder receipts");
            Check(p.LadderFor(Wild).StarIndex == wins.Last().Ladder.StarsAfter && wins.Last().Ladder.StarsAfter > 0
                && wins[0].Ladder.StarsBefore == 0 && wins[0].Ladder.RatingBefore == LadderRules.StartRating,
                "WildLadderSeparate: the Wild stars move from a fresh start");
            Check(SameLadder(p.Ladder, standard) && p.CasualRating == casualRating && p.RankedHistory.Count == 2
                && Xml(p.RankedHistory.Select(m => m.Ladder).ToArray()) == standardReceipts && p.RankedHistoryFor(Wild).Count == 3,
                "WildLadderSeparate: the Standard ladder, Casual rating and receipts stay equal");
            Check(Read(path).WildLadderState.StarIndex == p.LadderFor(Wild).StarIndex, "the Wild ladder is saved");
            // WildRankedCountsForCasual (owner answer 2026-12-08): the Casual queue's ranked index counts Standard and Wild
            // ranked games; the Standard ladder's own count stays Standard only.
            Check(p.CasualRankedIndex == 5 && p.RankedMatchCount == 2, "WildRankedCountsForCasual: Casual counts both formats' ranked games: "
                + p.CasualRankedIndex + " / " + p.RankedMatchCount);
        }
        using (var p = new LocalProfile(path))
            Check(p.RankedHistoryFor(Wild).Count == 3 && p.LadderFor(Wild).StarIndex > 0, "a save with a Wild ladder loads and replays");

        // WildCasualSeparate: a Wild Casual match (a Wild deck in Casual) moves only the Wild Casual rating.
        string casualPath = Path.Combine(root, "wild-casual.xml");
        using (var p = new LocalProfile(casualPath))
        {
            long id = p.CreateDraft("Wild deck", "HERO_08", Wild).Id;
            p.SaveDraft(id, "Wild deck", "HERO_08", StandardDeckFixture.Deck(p, "HERO_08"), p.GetDraft(id).SortOrder);
            Play(p, "Won", false, "mage", casual: true);
            var standard = p.Ladder;
            double casualRating = p.CasualRating, wildSeed = p.CasualRatingFor(Wild);
            var wild = Play(p, "Won", false, "custom:" + id, casual: true);
            Check(wild.Format == Wild && wild.Casual != null && wild.Ladder == null && wild.Casual.RatingBefore == wildSeed
                && wildSeed == CasualRules.Seed(LadderRules.StartRating) && p.CasualRatingFor(Wild) == wild.Casual.RatingAfter
                && p.CasualRating == casualRating && SameLadder(p.Ladder, standard) && SameLadder(p.LadderFor(Wild), LadderRules.Fresh()),
                "WildCasualSeparate: only the Wild Casual rating moves");
            var again = Play(p, "Lost", false, "custom:" + id, casual: true);
            Check(again.Casual.RatingBefore == wild.Casual.RatingAfter && p.CasualRating == casualRating, "Wild Casual receipts chain on their own");
        }
        using (var p = new LocalProfile(casualPath))
            Check(p.CasualRatingFor(Wild) != p.CasualRating && Read(casualPath).WildCasualRating.HasValue, "a save with a Wild Casual rating loads");

        // QuestsCountWild: a Wild win pays the same reward roll, class XP and win-portrait count as a Standard win (C7).
        string questPath = Path.Combine(root, "wild-rewards.xml");
        using (var p = new LocalProfile(questPath))
        {
            int gold = p.Gold, xp = p.ClassXp["HERO_08"];
            var win = Play(p, "Won", true);
            var roll = LocalEconomy.RewardV7("Won", 10, false, win.RewardFacts, LocalEconomy.RewardRollSeed(win.Id, win.Seed), p.GrindTier);
            Check(win.Gold == roll.Gold && win.DustReward == roll.Dust && p.Gold == gold + win.Gold + win.RivalGold
                && p.ClassXp["HERO_08"] == xp + p.GrindTier.ClassXp(LocalCoreProgression.Xp("Won", false)) && LocalProfile.XpWin(win),
                "QuestsCountWild: a Wild win pays match gold, class XP and counts as a ranked win");
        }

        // WildTierRewardOnce (owner answer W0-2): the first ladder to cross a tier pays it; the other ladder never pays it again.
        string tierPath = Path.Combine(root, "wild-tiers.xml");
        using (var p = new LocalProfile(tierPath))
        {
            int Packs() => p.PackInventory.Where(x => x.PackType == "STANDARD").Sum(x => x.Count);
            int packs = Packs();
            LocalMatchRecord crossing;
            do crossing = Play(p, "Won", true); while (crossing.TierRewards.Count == 0);
            var tiers = crossing.TierRewards.Select(r => r.MilestoneId).ToList();
            int paid = Packs() - packs;
            Check(tiers[0] == "floor:bronze-5" && Read(tierPath).WildLadderState.FloorsRewarded.SequenceEqual(tiers) && paid > 0,
                "a Wild tier pays its reward the first time: " + string.Join(",", tiers) + " packs +" + paid);
            packs = Packs();
            int wildIndex = p.LadderFor(Wild).StarIndex;
            do Play(p, "Won", false); while (p.Ladder.StarIndex < wildIndex);
            var standardTiers = p.History.Where(m => m.Format == null && m.TierRewards != null).SelectMany(m => m.TierRewards).Select(r => r.MilestoneId).ToList();
            Check(!standardTiers.Intersect(tiers).Any() && (standardTiers.Count != 0 || Packs() == packs)
                && !(Read(tierPath).LadderState?.FloorsRewarded ?? new List<string>()).Intersect(tiers).Any(),
                "WildTierRewardOnce: the Standard ladder crossing the same tiers pays nothing for them");
        }
        using (var p = new LocalProfile(tierPath))
            Check(p.PendingMilestoneCatchUp == null, "the catch-up never re-pays a tier the Wild ladder paid");
        WildUnratedPlacement(root);
        Console.WriteLine("PASS Wild ladder: WildLadderSeparate, WildRankedCountsForCasual, WildCasualSeparate, QuestsCountWild, WildTierRewardOnce, WildUnratedPlacement");
    }
}
