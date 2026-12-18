using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

// Meta-deck generator (README.md). Reads tools/meta-decks/meta-decks.json (the researched Standard meta decklists, each
// with era, snapshot date, archetype, class, plan and source), decodes each deck code (Hearthstone deckstring) to engine card
// ids through the engine's dbf index, validates it against the engine and writes data/npc/meta-decks-v1.json in the NPC deck
// library's schema plus an era block, and tools/meta-decks/meta-decks-v1-report.txt (every dropped deck and why, every
// archetype-only entry). Deterministic: the same tree writes the same bytes.
internal static class Program
{
    private static readonly string[] Plans = { "aggro", "tempo", "midrange", "control", "combo" };
    private static readonly Dictionary<string, string> Heroes = new Dictionary<string, string>(StringComparer.Ordinal) {
        ["WARRIOR"] = "HERO_01", ["SHAMAN"] = "HERO_02", ["ROGUE"] = "HERO_03", ["PALADIN"] = "HERO_04", ["HUNTER"] = "HERO_05",
        ["DRUID"] = "HERO_06", ["WARLOCK"] = "HERO_07", ["MAGE"] = "HERO_08", ["PRIEST"] = "HERO_09", ["DEMONHUNTER"] = "HERO_10",
        ["DEATHKNIGHT"] = "HERO_11" };

    private sealed class Decoded
    {
        public List<int> Main = new List<int>();
        public List<KeyValuePair<int, int>> Side = new List<KeyValuePair<int, int>>();   // (card dbf, owner dbf)
    }

    private sealed class Kept
    {
        public string Id, Name, Class, Hero, Plan, Era, Snapshot, Url, SourceDate, Code, Changes;
        public List<string> Main;
        public SortedDictionary<string, List<string>> Sideboards;
        public List<string> LegalAt;
        public bool StandardToday, Wild, WildUpstream;
    }

    private static int Main(string[] args)
    {
        string repo = args.Length > 1 && args[0] == "--repo" ? args[1] : FindRepo();
        string input = Path.Combine(repo, "tools", "meta-decks", "meta-decks.json");
        string output = Path.Combine(repo, "data", "npc", "meta-decks-v1.json");
        string reportPath = Path.Combine(repo, "tools", "meta-decks", "meta-decks-v1-report.txt");
        var root = (Dictionary<string, object>)MiniJSON.Json.Deserialize(File.ReadAllText(input));
        var rows = ((List<object>)root["decks"]).Cast<Dictionary<string, object>>().ToList();
        var policy = OfflinePoolPolicy.Load();
        var wildAdmitted = new HashSet<string>(SabberStoneCore.Loader.WildCatalog.AdmittedIds, StringComparer.Ordinal);

        var kept = new List<Kept>();
        var dropped = new List<string[]>();     // year, line
        var archetypeOnly = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            string era = Text(row, "era"), snapshot = Text(row, "snapshot_date"), archetype = Text(row, "archetype");
            string cls = Text(row, "class"), plan = Text(row, "plan"), code = Text(row, "deck_code");
            string label = snapshot + " " + cls + " " + archetype + " (" + era + ")";
            if (code == null) { archetypeOnly.Add(label + " [" + plan + "] " + Text(row, "source_url")); continue; }
            string Drop(string reason) { dropped.Add(new[] { snapshot.Substring(0, 4), label + ": " + reason }); return null; }
            if (!Plans.Contains(plan)) { Drop("unknown plan " + plan); continue; }
            if (!Heroes.TryGetValue(cls ?? "", out string hero)) { Drop("unknown class " + cls); continue; }
            Decoded decoded;
            try { decoded = Decode(code); }
            catch (Exception e) { Drop("deck code does not decode: " + e.Message); continue; }
            string why = null;
            var main = new List<string>();
            foreach (int dbf in decoded.Main)
            {
                var card = ByDbf(dbf);
                if (card == null) { why = why ?? "unknown dbf " + dbf; continue; }
                main.Add(card.Id);
            }
            var sideboards = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var pair in decoded.Side)
            {
                Card card = ByDbf(pair.Key), owner = ByDbf(pair.Value);
                if (card == null || owner == null) { why = why ?? "unknown sideboard dbf " + (card == null ? pair.Key : pair.Value); continue; }
                if (!sideboards.TryGetValue(owner.Id, out var list)) sideboards.Add(owner.Id, list = new List<string>());
                list.Add(card.Id);
            }
            if (why != null) { Drop(why); continue; }
            string changes = null;
            // A deck code lists a Fabled card without its companions: the engine's deck holds the bundle (FabledRules).
            if (main.Any(FabledRules.IsFabled) && FabledRules.DeckErrors(main).Any())
            {
                var expanded = FabledRules.ExpandForDeckbuilding(main.Where(c => !FabledRules.IsCompanion(c))).ToList();
                if (!FabledRules.DeckErrors(expanded).Any()) { main = expanded; changes = "Fabled companions added (FabledRules bundle)"; }
            }
            var heroClass = (CardClass)Enum.Parse(typeof(CardClass), cls);
            why = Validate(main, sideboards, heroClass);
            if (why != null) { Drop(why); continue; }
            string id = "npc-meta-" + snapshot + "-" + Slug(cls) + "-" + Slug(archetype);
            if (id.Length > 64) id = id.Substring(0, 64).TrimEnd('-');
            if (!ids.Add(id)) { Drop("duplicate of " + id); continue; }
            var cards = main.Select(Cards.FromId).ToList();
            kept.Add(new Kept {
                Id = id, Name = archetype, Class = cls, Hero = hero, Plan = plan, Era = era, Snapshot = snapshot,
                Url = Text(row, "source_url"), SourceDate = Text(row, "source_date"), Code = code, Changes = changes,
                Main = main, Sideboards = sideboards,
                LegalAt = RewindFormat.Points.Where(p => cards.All(c => RewindFormat.IsLegal(c, p))).Select(p => p.Id).ToList(),
                StandardToday = cards.All(policy.IsStandard),
                // Wild: the engine's Wild rule (WildFormat) for every main-deck card. The upstream Wild queue's narrower list
                // (LocalDecks.IsLegalWildCard) is checked at match start.
                Wild = cards.All(SabberStoneCore.Model.RandomPools.WildFormat.IsWildLegal),
                WildUpstream = main.All(cid => policy.IsStandard(Cards.FromId(cid)) || wildAdmitted.Contains(cid)),
            });
        }
        kept = kept.OrderBy(k => k.Snapshot, StringComparer.Ordinal).ThenBy(k => k.Id, StringComparer.Ordinal).ToList();
        File.WriteAllText(output, Json(kept), new UTF8Encoding(false));
        File.WriteAllText(reportPath, Report(rows.Count, kept, dropped, archetypeOnly), new UTF8Encoding(false));
        Console.WriteLine("meta decks: " + kept.Count + " kept, " + dropped.Count + " dropped, " + archetypeOnly.Count + " archetype-only");
        return 0;
    }

    private static string FindRepo()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !(Directory.Exists(Path.Combine(dir.FullName, "plugin")) && Directory.Exists(Path.Combine(dir.FullName, "engine"))))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repository root not found; pass --repo DIR");
    }

    private static string Text(Dictionary<string, object> row, string key) => row.TryGetValue(key, out var v) ? v as string : null;

    private static Card ByDbf(int dbf)
    {
        try { return Cards.FromAssetId(dbf); } catch (KeyNotFoundException) { return null; }
    }

    // Deck rules the plugin checks when it builds the NPC deck (LocalDeck.Build, NpcDeckLibrary.Validate), plus copy
    // limits by card identity (any printing), the class and "implemented in the engine".
    private static string Validate(List<string> main, SortedDictionary<string, List<string>> sideboards, CardClass heroClass)
    {
        foreach (string id in main.Distinct())
        {
            var card = Cards.FromId(id);
            if (!card.Implemented) return "not implemented in the engine: " + id + " " + card.Name;
            if (!card.Collectible && !FabledRules.IsCompanion(id)) return "not collectible: " + id + " " + card.Name;
            if (id.StartsWith("VAN_", StringComparison.Ordinal)) return "Classic copy " + id;
            if (card.Class != CardClass.NEUTRAL && !CardClassRules.IsAllowedInDeck(card, heroClass))
                return "card of another class: " + id + " " + card.Name + " (" + card.Class + ")";
        }
        foreach (var g in main.GroupBy(id => Cards.FromId(id).Identity))
        {
            var card = Cards.FromId(g.First());
            if (g.Count() > card.MaxAllowedInDeck) return "copy limit: " + g.Count() + "x " + card.Id + " " + card.Name;
        }
        var fabled = FabledRules.DeckErrors(main).FirstOrDefault();
        if (fabled != null) return fabled;
        int size = FabledRules.DeckSize(main);
        if (main.Count != size) return main.Count + " cards, the deck's rule is " + size;
        foreach (var board in sideboards)
            foreach (string id in board.Value)
                if (!Cards.FromId(id).Implemented) return "sideboard card not implemented: " + id;
        try
        {
            DeckbuildingRules.Validate(main, sideboards.ToDictionary(r => r.Key, r => r.Value.ToArray()), FormatType.FT_WILD);
        }
        catch (InvalidOperationException e) { return "deckbuilding rules: " + e.Message; }
        return null;
    }

    // Hearthstone deckstring: base64 of varints. 0, version 1, format, heroes, singles, doubles, n-copies, then an optional
    // sideboard block (flag 1, singles (card, owner), doubles (card, owner), n-copies (card, n, owner)).
    private static Decoded Decode(string code)
    {
        byte[] bytes = Convert.FromBase64String(code.Trim());
        int at = 0;
        int Next()
        {
            int value = 0, shift = 0;
            while (true)
            {
                if (at >= bytes.Length) throw new FormatException("truncated");
                byte b = bytes[at++];
                value |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) return value;
                shift += 7;
                if (shift > 28) throw new FormatException("varint too long");
            }
        }
        var d = new Decoded();
        if (Next() != 0) throw new FormatException("bad header");
        if (Next() != 1) throw new FormatException("unsupported version");
        Next();   // format
        int heroes = Next();
        for (int i = 0; i < heroes; i++) Next();
        for (int copies = 1; copies <= 3; copies++)
        {
            int n = Next();
            for (int i = 0; i < n; i++)
            {
                int dbf = Next();
                int count = copies == 3 ? Next() : copies;
                for (int c = 0; c < count; c++) d.Main.Add(dbf);
            }
        }
        if (at < bytes.Length && Next() == 1)
            for (int copies = 1; copies <= 3; copies++)
            {
                int n = Next();
                for (int i = 0; i < n; i++)
                {
                    int dbf = Next();
                    int count = copies == 3 ? Next() : copies;
                    int owner = Next();
                    for (int c = 0; c < count; c++) d.Side.Add(new KeyValuePair<int, int>(dbf, owner));
                }
            }
        return d;
    }

    private static string Slug(string text)
    {
        var sb = new StringBuilder();
        foreach (char ch in text.ToLowerInvariant())
        {
            if (ch >= 'a' && ch <= 'z' || ch >= '0' && ch <= '9') sb.Append(ch);
            else if (sb.Length > 0 && sb[sb.Length - 1] != '-') sb.Append('-');
        }
        return sb.ToString().Trim('-');
    }

    // Pilot and tag defaults per plan: the same scale as decks-v1.json (pilotDifficulty 1 easy .. 5 hard; annoyance 0..3).
    private static int Difficulty(string plan) => plan == "aggro" ? 2 : plan == "control" || plan == "combo" ? 4 : 3;
    private static int Annoyance(string plan) => plan == "combo" ? 2 : 1;

    private static string Json(List<Kept> decks)
    {
        var w = new StringBuilder();
        w.Append("{\n");
        w.Append(" \"schema\": 1,\n \"libraryVersion\": 1,\n \"activeMeta\": \"standard-meta\",\n");
        w.Append(" \"_doc\": ").Append(Q("Meta-deck AI opponents (HANDOFF 3.19): researched Standard meta decklists per era, decoded from their deck codes. "
            + "Admission \"meta\": never a ladder, Casual or inference deck; the match start picks one that is legal in the selected card list (MetaDeckLibrary).")).Append(",\n");
        w.Append(" \"_generated\": ").Append(Q("tools/meta-decks (dotnet run -c Release) from tools/meta-decks/meta-decks.json; never hand-edit")).Append(",\n");
        w.Append(" \"decks\": [");
        for (int i = 0; i < decks.Count; i++)
        {
            var k = decks[i];
            w.Append(i == 0 ? "\n" : ",\n");
            w.Append("  {\n");
            w.Append("   \"id\": ").Append(Q(k.Id)).Append(",\n");
            w.Append("   \"version\": 1,\n");
            w.Append("   \"name\": ").Append(Q(k.Name)).Append(",\n");
            w.Append("   \"hero\": ").Append(Q(k.Hero)).Append(",\n");
            w.Append("   \"class\": ").Append(Q(k.Class)).Append(",\n");
            w.Append("   \"origin\": ").Append(Q("meta:" + k.Snapshot)).Append(",\n");
            w.Append("   \"admission\": \"meta\",\n");
            w.Append("   \"tags\": {\n    \"archetype\": ").Append(Q(k.Plan)).Append(",\n    \"powerTier\": 2,\n    \"pilotDifficulty\": ")
                .Append(Difficulty(k.Plan)).Append(",\n    \"annoyance\": ").Append(Annoyance(k.Plan))
                .Append(",\n    \"fun\": 3,\n    \"bands\": [\n     \"bronze\",\n     \"legend\"\n    ]\n   },\n");
            w.Append("   \"source\": {\n    \"site\": ").Append(Q(Site(k.Url))).Append(",\n    \"url\": ").Append(Q(k.Url))
                .Append(",\n    \"accessed\": ").Append(Q(k.SourceDate)).Append(",\n    \"deckCode\": ").Append(Q(k.Code))
                .Append(",\n    \"changes\": ").Append(Q(k.Changes)).Append("\n   },\n");
            w.Append("   \"era\": {\n    \"name\": ").Append(Q(k.Era)).Append(",\n    \"snapshotDate\": ").Append(Q(k.Snapshot))
                .Append(",\n    \"plan\": ").Append(Q(k.Plan)).Append(",\n    \"standardToday\": ").Append(k.StandardToday ? "true" : "false")
                .Append(",\n    \"wild\": ").Append(k.Wild ? "true" : "false").Append(",\n    \"legalAt\": [");
            w.Append(string.Join(",", k.LegalAt.Select(p => "\n     " + Q(p)))).Append(k.LegalAt.Count == 0 ? "]\n   },\n" : "\n    ]\n   },\n");
            w.Append("   \"cards\": [");
            var rows = k.Main.GroupBy(id => id).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
            w.Append(string.Join(",", rows.Select(g => "\n    {\n     \"id\": " + Q(g.Key) + ",\n     \"count\": " + g.Count() + "\n    }")));
            w.Append("\n   ]");
            if (k.Sideboards.Count != 0)
            {
                w.Append(",\n   \"sideboards\": [");
                w.Append(string.Join(",", k.Sideboards.Select(b => "\n    {\n     \"owner\": " + Q(b.Key) + ",\n     \"cards\": ["
                    + string.Join(",", b.Value.GroupBy(id => id).OrderBy(g => g.Key, StringComparer.Ordinal)
                        .Select(g => "\n      {\n       \"id\": " + Q(g.Key) + ",\n       \"count\": " + g.Count() + "\n      }"))
                    + "\n     ]\n    }")));
                w.Append("\n   ]");
            }
            w.Append("\n  }");
        }
        w.Append("\n ]\n}\n");
        return w.ToString();
    }

    private static string Site(string url)
    {
        if (url == null) return null;
        string host = new Uri(url).Host;
        return host.StartsWith("www.", StringComparison.Ordinal) ? host.Substring(4) : host;
    }

    private static string Q(string s)
    {
        if (s == null) return "null";
        var sb = new StringBuilder("\"");
        foreach (char c in s)
        {
            if (c == '"' || c == '\\') sb.Append('\\').Append(c);
            else if (c < 0x20 || c > 0x7E) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
            else sb.Append(c);
        }
        return sb.Append('"').ToString();
    }

    private static string Report(int total, List<Kept> kept, List<string[]> dropped, List<string> archetypeOnly)
    {
        var r = new StringBuilder();
        r.Append("meta-decks-v1 report (tools/meta-decks; input tools/meta-decks/meta-decks.json, ").Append(total).Append(" entries)\n\n");
        r.Append("kept ").Append(kept.Count).Append(", dropped ").Append(dropped.Count).Append(", archetype-only ").Append(archetypeOnly.Count).Append("\n\n");
        r.Append("by snapshot year (kept / dropped):\n");
        var years = kept.Select(k => k.Snapshot.Substring(0, 4)).Concat(dropped.Select(d => d[0])).Distinct().OrderBy(y => y, StringComparer.Ordinal);
        foreach (string y in years)
            r.Append("  ").Append(y).Append(": ").Append(kept.Count(k => k.Snapshot.StartsWith(y, StringComparison.Ordinal)))
                .Append(" / ").Append(dropped.Count(d => d[0] == y)).Append("\n");
        r.Append("\nby plan (kept): ").Append(string.Join(", ", Plans.Select(p => p + " " + kept.Count(k => k.Plan == p)))).Append("\n");
        r.Append("standard today: ").Append(kept.Count(k => k.StandardToday)).Append("; Wild-legal (WildFormat): ").Append(kept.Count(k => k.Wild))
            .Append(", of which in the upstream Wild card list: ").Append(kept.Count(k => k.Wild && k.WildUpstream))
            .Append("; legal at no rewind point: ").Append(kept.Count(k => k.LegalAt.Count == 0)).Append("\n");
        r.Append("\nlegal decks per rewind point (deck count, of which snapshot on or before the point):\n");
        foreach (var p in RewindFormat.Points)
        {
            var legal = kept.Where(k => k.LegalAt.Contains(p.Id)).ToList();
            r.Append("  ").Append(p.Id).Append(" ").Append(legal.Count).Append(" (")
                .Append(legal.Count(k => string.CompareOrdinal(k.Snapshot, p.Date) <= 0)).Append(")\n");
        }
        r.Append("\ndecks legal at no rewind point (Wild and today's Standard only):\n");
        foreach (var k in kept.Where(k => k.LegalAt.Count == 0))
        {
            // The point in force on the snapshot date (or the first point when the snapshot is older), and its illegal cards.
            var point = RewindFormat.Points.LastOrDefault(p => string.CompareOrdinal(p.Date, k.Snapshot) <= 0) ?? RewindFormat.Points[0];
            var after = RewindFormat.Points.FirstOrDefault(p => string.CompareOrdinal(p.Date, k.Snapshot) > 0);
            string Illegal(RewindFormat.Point p) => p == null ? "-" : p.Id + ": " + string.Join(" ", k.Main.Distinct()
                .Where(id => !RewindFormat.IsLegal(Cards.FromId(id), p)).OrderBy(id => id, StringComparer.Ordinal));
            r.Append("  ").Append(k.Id).Append(" | illegal at ").Append(Illegal(point)).Append(" | at ").Append(Illegal(after)).Append("\n");
        }
        r.Append("\ndropped:\n");
        foreach (var d in dropped) r.Append("  ").Append(d[1]).Append("\n");
        r.Append("\narchetype-only (no deck code; not a deck):\n");
        foreach (string a in archetypeOnly) r.Append("  ").Append(a).Append("\n");
        return r.ToString();
    }
}
