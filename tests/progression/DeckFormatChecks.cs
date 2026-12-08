using System.Xml.Serialization;

// W0.6 (Review Focus 5): a deck's saved Format follows the client's deck format on every save path, and a save with no Wild
// data keeps its bytes (every Wild field is optional and absent until used).
internal static class DeckFormatChecks
{
    const string Wild = LocalProfile.WildDeckFormat, Standard = LocalProfile.StandardFormat;
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    static LocalProfileData Read(string path) { using var s = File.OpenRead(path); return (LocalProfileData)new XmlSerializer(typeof(LocalProfileData)).Deserialize(s); }
    static void Write(string path, LocalProfileData p) { using var s = File.Create(path); new XmlSerializer(typeof(LocalProfileData)).Serialize(s, p); }

    internal static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "hs-deck-format-" + Guid.NewGuid());
        Directory.CreateDirectory(root);
        try { DeckFormatFollowsClient(root); SaveBytesUnchanged(root); }
        finally { Directory.Delete(root, true); }
        Console.WriteLine("PASS deck format: DeckFormatFollowsClient, SaveBytesUnchanged");
    }

    static void DeckFormatFollowsClient(string root)
    {
        string path = Path.Combine(root, "deck-format.xml");
        List<string> cards;
        long id;
        using (var p = new LocalProfile(path))
        {
            cards = StandardDeckFixture.Deck(p, "HERO_08");
            id = p.CreateDraft("Format deck", "HERO_08").Id;
            Check(p.GetDraft(id).Format == Standard, "a new deck without a format is Standard");
        }
        var data = Read(path);
        data.Collection.Add(new LocalCardCount { Id = "EX1_284", Count = 2, Acquired = 2 });
        Write(path, data);
        var entries = cards.Take(29).Append("EX1_284").Select(card => new LocalDeckCard { Id = card }).ToArray();
        using (var p = new LocalProfile(path))
        {
            long rank = p.GetDraft(id).SortOrder;
            // The native save path (NativeUIProbe.CommitLocalDraft) passes the client's CollectionDeck.FormatType as
            // ProfileDeckFormat: FT_WILD is "Wild", FT_STANDARD is "Standard".
            NativeUIProjection.SaveNativeDraft(profile: p, id: id, name: "Format deck", hero: "HERO_08", entries: entries,
                boards: Array.Empty<LocalSideboard>(), sortOrder: rank, format: Wild);
            Check(p.GetDraft(id).Format == Wild && p.CanQueue(id, Wild, false), "DeckFormatFollowsClient: an FT_WILD save stores Wild");
            // Converted to Standard in the client: the deck still saves, and Standard ranked refuses it naming EX1_284.
            NativeUIProjection.SaveNativeDraft(p, id, "Format deck", "HERO_08", entries, Array.Empty<LocalSideboard>(), rank, format: Standard);
            Check(p.GetDraft(id).Format == Standard && !p.CanQueue(id, Standard, false)
                && p.NotPlayableReason(id, Standard, false).Contains("EX1_284") && p.WildCards(id).SequenceEqual(new[] { "EX1_284" }),
                "DeckFormatFollowsClient: a Wild deck converted to Standard saves and is refused by Standard ranked, naming EX1_284");
            // A cosmetics-only save (cards untouched) carries the client's format too; null keeps the saved one.
            p.SaveDraftCosmetics(id, "Format deck", null, Wild);
            Check(p.GetDraft(id).Format == Wild, "a rename or cosmetics save writes the client's format");
            p.SaveDraftCosmetics(id, "Format deck", null);
            Check(p.GetDraft(id).Format == Wild, "a save without a format keeps the saved one");
            var premium = entries.Select(card => new LocalDeckCard { Id = card.Id }).ToArray();
            p.SavePremiumDraft(id, "Format deck", "HERO_08", premium, rank, null, null, Standard);
            Check(p.GetDraft(id).Format == Standard, "the premium save path writes the client's format");
            bool refused = false;
            try { p.SaveDraftCosmetics(id, "Format deck", null, "Twist"); } catch (ArgumentException) { refused = true; }
            Check(refused && p.GetDraft(id).Format == Standard, "an unknown format is refused and nothing changes");
        }
        using (var p = new LocalProfile(path))
            Check(p.GetDraft(id).Format == Standard, "the format survives a reload");
    }

    // A current (V17) save that holds no Wild data keeps every byte: load it and commit a no-op change.
    static void SaveBytesUnchanged(string root)
    {
        string path = Path.Combine(root, "save-bytes.xml");
        using (var p = new LocalProfile(path))
        {
            var match = p.Begin("mage", "priest", 1);
            p.Settle(match.Id, "Won", 10, false);
            p.AcknowledgeRewardPresentation(match.Id);
            match = p.Begin("mage", "priest", 2, null, null, null, CasualRules.Mode);
            p.Settle(match.Id, "Lost", 10, false);
            p.AcknowledgeRewardPresentation(match.Id);
        }
        byte[] before = File.ReadAllBytes(path);
        string text = System.Text.Encoding.UTF8.GetString(before);
        Check(Read(path).Version == LocalProfile.SaveVersion && !text.Contains("<PlayFormat") && !text.Contains("<WildLadderState")
            && !text.Contains("<WildCasualRating") && !text.Contains("<Format>Wild"), "SaveBytesUnchanged: no Wild element in a Standard save");
        using (var p = new LocalProfile(path))
        {
            p.SetPreferredPlayFormat(false);
            Check(File.ReadAllBytes(path).SequenceEqual(before), "SaveBytesUnchanged: an unchanged format choice does not commit");
            p.SetPreferredPlayFormat(true);
            Check(File.ReadAllText(path).Contains("<PlayFormat>Wild</PlayFormat>"), "SaveBytesUnchanged: the Wild choice is saved");
            p.SetPreferredPlayFormat(false);
        }
        Check(File.ReadAllBytes(path).SequenceEqual(before), "SaveBytesUnchanged: a V17 save with no Wild data round-trips byte-identically");
    }
}
