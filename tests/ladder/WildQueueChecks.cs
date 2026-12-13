using System.Xml.Serialization;

// W0.6 (Review Focus 2): the queue rule. Standard ranked takes a Standard deck with no Wild card; Wild ranked any deck whose
// cards are all Wild-legal; Casual plays the deck's own format. The pending record's Format is the pool the match plays on.
internal static class WildQueueChecks
{
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static LocalProfileData Read(string path) { using var s = File.OpenRead(path); return (LocalProfileData)new XmlSerializer(typeof(LocalProfileData)).Deserialize(s); }
    static void Write(string path, LocalProfileData p) { using var s = File.Create(path); new XmlSerializer(typeof(LocalProfileData)).Serialize(s, p); }

    static LocalMatchRecord Start(LocalProfile p, long deck, int seed, bool wildQueue, bool casual)
    {
        if (wildQueue) p.ArmWildQueue();
        try { return p.Begin("custom:" + deck, "priest", seed, null, null, null, casual ? CasualRules.Mode : null); }
        finally { p.DisarmDebugScenario(); }
    }
    static void Finish(LocalProfile p, LocalMatchRecord match)
    {
        p.Settle(match.Id, "Won", 10, false);
        p.AcknowledgeRewardPresentation(match.Id);
    }
    static string Refusal(Func<object> start)
    {
        try { start(); } catch (InvalidOperationException error) { return error.Message; }
        throw new Exception("expected a refused start");
    }

    internal static void Run(string root)
    {
        const string Wild = LocalProfile.WildDeckFormat, Standard = LocalProfile.StandardFormat;
        string path = Path.Combine(root, "wild-queue.xml");
        List<string> cards;
        long standardId, wildId;
        using (var p = new LocalProfile(path))
        {
            cards = StandardDeckFixture.Deck(p, "HERO_08");
            standardId = p.CreateDraft("Standard deck", "HERO_08").Id;
            p.SaveDraft(standardId, "Standard deck", "HERO_08", cards, p.GetDraft(standardId).SortOrder);
            wildId = p.CreateDraft("Wild deck", "HERO_08", Wild).Id;
        }
        // Two Azure Drakes (Classic: Wild-legal, not Standard) owned, as an opened Legacy pack would leave them.
        var data = Read(path);
        data.Collection.Add(new LocalCardCount { Id = "EX1_284", Count = 2, Acquired = 2 });
        Write(path, data);
        var wildCards = cards.Take(29).Append("EX1_284").ToList();
        using (var p = new LocalProfile(path))
        {
            p.SaveDraft(wildId, "Wild deck", "HERO_08", wildCards, p.GetDraft(wildId).SortOrder);
            Check(p.GetDraft(standardId).Format == Standard && p.GetDraft(wildId).Format == Wild, "decks keep their formats");

            // A Standard deck queues Standard ranked, Wild ranked and Casual.
            Check(p.CanQueue(standardId, Standard, false) && p.CanQueue(standardId, Wild, false) && p.CanQueue(standardId, Standard, true)
                && p.CanQueue(standardId, Wild, true) && p.IsDeckComplete(standardId), "QueueFormatRules: a Standard deck queues everywhere");
            // A Wild deck with EX1_284 queues Wild ranked and Casual, not Standard ranked, and the reason names the Wild card.
            Check(p.CanQueue(wildId, Wild, false) && p.CanQueue(wildId, Standard, true) && p.IsDeckComplete(wildId)
                && !p.CanQueue(wildId, Standard, false) && p.NotPlayableReason(wildId, Standard, false).Contains("EX1_284"),
                "QueueFormatRules: a Wild deck queues Wild ranked and Casual, Standard ranked refuses it with the Wild-card reason");
            Check(Refusal(() => Start(p, wildId, 1, false, false)).Contains("EX1_284") && p.Pending == null,
                "QueueFormatRules: Begin on the Standard queue refuses the Wild deck and leaves no pending match");

            // The match's format: the Wild queue, or Casual with a Wild deck; a Standard deck in Casual stays Standard.
            var match = Start(p, standardId, 2, true, false);
            Check(match.Format == Wild && match.Mode == null, "a Standard deck in the Wild queue plays a Wild ranked match");
            Finish(p, match);
            match = Start(p, wildId, 3, true, false);
            Check(match.Format == Wild, "a Wild deck in the Wild queue plays a Wild ranked match");
            Finish(p, match);
            match = Start(p, wildId, 4, false, true);
            Check(match.Format == Wild && CasualRules.IsCasual(match.Mode), "a Wild deck in Casual plays on the Wild pool");
            Finish(p, match);
            match = Start(p, standardId, 5, false, true);
            Check(match.Format == null, "a Standard deck in Casual plays on the Standard pool");
            Finish(p, match);
            match = Start(p, standardId, 6, false, false);
            Check(match.Format == null, "a Standard deck in the Standard queue plays Standard");
            Finish(p, match);
            p.ArmWildQueue();
            bool refused = false;
            try { p.Begin("custom:" + standardId, "priest", 7, null, null, null, CasualRules.Mode); }
            catch (ArgumentException) { refused = true; }
            finally { p.DisarmDebugScenario(); }
            Check(refused && p.Pending == null, "the Wild queue is Ranked only");
        }
        // A saved deck holding a card no Wild deck may hold (an ignored set's card) queues nowhere and names it.
        data = Read(path);
        var bad = data.CustomDecks.Single(deck => deck.Id == wildId);
        bad.Cards[0] = "CORE_VAN_EX1_572";   // a Vanilla-set card: an ignored set, neither Standard nor Wild
        Write(path, data);
        using (var p = new LocalProfile(path))
        {
            Check(!p.CanQueue(wildId, Wild, false) && !p.CanQueue(wildId, Standard, false) && !p.CanQueue(wildId, Standard, true)
                && !p.IsDeckComplete(wildId) && p.NotPlayableReason(wildId, Wild, false).Contains("CORE_VAN_EX1_572"),
                "QueueFormatRules: a deck holding a card that is not Wild-legal queues nowhere");
        }
        Console.WriteLine("PASS Wild queue: QueueFormatRules (Standard ranked, Wild ranked and Casual by deck format)");
    }
}
