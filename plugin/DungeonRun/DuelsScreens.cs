using System;
using System.Collections.Generic;
using System.Linq;

// Duels' in-game screens (docs/design/duels.md, HANDOFF 3.18), client-free: every page the run menu shows (the mode choice, the
// hero, Hero Power and Signature picks, the deck step, the next game, the offers, the deck list, Retire and the run's end) and
// what each of its rows does to the run. NativeDuelsUI draws a page on the Dungeon Run menu board (NativeDungeonRunMenu) and
// commits through RetailAdventureRuntime.Mutate; the verify suite c-duels walks whole runs through these pages. The Build Deck
// editor's Duels rules (15 cards, one copy of each, the Duels pool) are here too (DuelsEditorRules).

internal enum DuelsCommand { Mode, Hero, Power, Signature, Editor, Suggest, Fight, Take, Deck, Page, Retire, ConfirmRetire, NewRun, Finish, Back, Close }

/// <summary>What the menu does after a row: redraw, open the Build Deck editor, start the game, or close.</summary>
internal enum DuelsEffect { Refresh, OpenEditor, Fight, Close }

internal sealed class DuelsRow
{
    internal string Id, Label;
    internal DuelsCommand Command;
    internal string Arg;
    internal int Index;
    internal bool Enabled = true;
}

internal sealed class DuelsPage
{
    internal string Header = "Duels";
    internal readonly List<string> Lines = new List<string>();
    internal readonly List<DuelsRow> Rows = new List<DuelsRow>();
    internal DuelsRow Row(string id, string label, DuelsCommand command, string arg = null, int index = 0, bool enabled = true)
    {
        var row = new DuelsRow { Id = id, Label = label, Command = command, Arg = arg, Index = index, Enabled = enabled };
        Rows.Add(row);
        return row;
    }
}

/// <summary>The menu's own state (never saved): the mode shown (0: the mode choice), the deck list and its page, the Retire
/// confirmation and the caption.</summary>
internal sealed class DuelsView
{
    internal int Mode;
    internal bool Deck, ConfirmRetire;
    internal int DeckPage;
    internal string Message;
}

/// <summary>What the screens need from the host: card names and texts, the owned check, the editor's availability and a seed.</summary>
internal sealed class DuelsHost
{
    internal Func<string, string> Name = id => id;
    internal Func<string, string> Text = id => null;
    internal Func<string, bool> Owned = id => true;
    internal Func<string, string> CopyGroup;
    internal bool EditorAvailable;
    internal Func<long> NewSeed = () => 1;
    // The button words. English here (c-duels runs without a client); NativeDuelsUI passes the client's own words through
    // NativeStrings, with these constants as the English fallback.
    internal const string CloseLabel = "Close";
    internal const string BackLabel = "Back";
    internal const string NextLabel = "Next";
    internal const string DoneLabel = "Done";
    internal string Close = CloseLabel, Back = BackLabel, Next = NextLabel, Done = DoneLabel;
}

internal static class DuelsScreens
{
    internal const int DeckPageSize = 12;

    internal static string ModeName(int mode) => mode == DuelsRun.Heroic ? "Heroic" : mode == DuelsRun.Casual ? "Casual" : "Duels";

    internal static string RecordLine(DuelsRecord record, Func<string, string> name)
    {
        if (record == null || record.Runs == 0) return "No finished runs yet.";
        string line = "Runs " + record.Runs + ", best " + record.BestWins + " wins, 12-win runs " + record.TwelveWinRuns + ".";
        var last = record.Last.Skip(Math.Max(0, record.Last.Count - 3)).Reverse().Select(r => name(r.Hero) + " " + r.Wins + "-" + r.Losses).ToList();
        return last.Count == 0 ? line : line + " Last: " + string.Join(", ", last) + ".";
    }

    internal static string StatusLabel(int mode, DuelsRunState run) =>
        ModeName(mode) + (run == null ? ": new run" : run.Phase == DuelsPhase.Ended ? ": run complete " + run.Wins + "-" + run.Losses
            : run.Phase < DuelsPhase.PreMatch ? ": setting up a run" : ": run " + run.Wins + "-" + run.Losses);

    internal static string OfferWords(string kind) =>
        kind == "passive1" || kind == "passive2" ? "a passive treasure (it acts in every game of the run)"
        : kind == "active1" || kind == "active2" ? "an active treasure (it is shuffled into your deck)"
        : "a bucket (its 3 cards go into your deck)";

    private static string Described(DuelsHost host, string id)
    {
        string text = host.Text(id);
        return string.IsNullOrEmpty(text) ? host.Name(id) : host.Name(id) + ": " + text;
    }

    /// <summary>The page for the view over the two modes' records (<paramref name="slot"/> by mode; null reads as empty).</summary>
    internal static DuelsPage Compose(DuelsRun rules, Func<int, DuelsModeRecord> slot, DuelsView view, DuelsHost host)
    {
        var page = new DuelsPage();
        if (!string.IsNullOrEmpty(view.Message)) page.Lines.Add(view.Message);
        if (view.Mode != DuelsRun.Heroic && view.Mode != DuelsRun.Casual)
        {
            page.Lines.Add("12 wins or 3 losses end a run. Heroic and Casual keep their own run and record.");
            foreach (int mode in new[] { DuelsRun.Heroic, DuelsRun.Casual })
            {
                var record = slot(mode);
                page.Lines.Add(ModeName(mode) + ": " + RecordLine(record?.Record, host.Name));
                page.Row("duels.mode." + mode, StatusLabel(mode, record?.Run), DuelsCommand.Mode, index: mode);
            }
            page.Row("duels.close", host.Close, DuelsCommand.Close);
            return page;
        }
        var s = slot(view.Mode)?.Run;
        string header = "Duels: " + ModeName(view.Mode);
        page.Header = header;
        if (s == null)
        {
            page.Row("duels.new", "Start a run", DuelsCommand.NewRun);
            page.Row("duels.back", host.Back, DuelsCommand.Back);
            return page;
        }
        if (view.ConfirmRetire)
        {
            page.Lines.Add(s.Games == 0 ? "Retire this run? No game was played: it is not counted."
                : "Retire this run at " + s.Wins + "-" + s.Losses + "? It counts as a finished run.");
            page.Row("duels.retire.yes", "Retire", DuelsCommand.ConfirmRetire);
            page.Row("duels.retire.no", "Keep playing", DuelsCommand.Back);
            return page;
        }
        if (view.Deck && s.Deck.Count > 0)
        {
            int pages = (s.Deck.Count + DeckPageSize - 1) / DeckPageSize;
            int at = Math.Max(0, Math.Min(view.DeckPage, pages - 1));
            page.Lines.Add("Deck: " + s.Deck.Count + " cards (page " + (at + 1) + " of " + pages + ").");
            page.Lines.Add(string.Join(", ", s.Deck.Select(host.Name).OrderBy(n => n, StringComparer.Ordinal).Skip(at * DeckPageSize).Take(DeckPageSize)));
            if (s.Passives.Count > 0) page.Lines.Add("Passive treasures: " + string.Join(", ", s.Passives.Select(host.Name)) + ".");
            page.Row("duels.deck.prev", "Previous", DuelsCommand.Page, index: -1, enabled: at > 0);
            page.Row("duels.deck.next", host.Next, DuelsCommand.Page, index: 1, enabled: at < pages - 1);
            page.Row("duels.back", host.Back, DuelsCommand.Back);
            return page;
        }
        switch (s.Phase)
        {
            case DuelsPhase.PickHero:
                page.Header = header + ": choose a hero";
                foreach (var id in s.HeroOffer)
                {
                    var hero = rules.Data.Hero(id);
                    page.Row("duels.hero." + id, host.Name(id) + " (" + string.Join(", ", hero.Classes.Select(ClassWord)) + ")", DuelsCommand.Hero, id);
                }
                break;
            case DuelsPhase.PickPower:
                page.Header = header + ": choose a Hero Power";
                page.Lines.Add(host.Name(s.Hero) + ".");
                foreach (var id in rules.PowerOffer(s)) { page.Lines.Add(Described(host, id)); page.Row("duels.power." + id, host.Name(id), DuelsCommand.Power, id); }
                break;
            case DuelsPhase.PickSignature:
                page.Header = header + ": choose a Signature Treasure";
                page.Lines.Add(host.Name(s.Hero) + " with " + host.Name(s.Power) + ". The treasure goes into your starting deck.");
                foreach (var id in rules.SignatureOffer(s)) page.Row("duels.signature." + id, host.Name(id), DuelsCommand.Signature, id);
                break;
            case DuelsPhase.BuildDeck:
            {
                page.Header = header + ": build your deck";
                var hero = rules.Data.Hero(s.Hero);
                int reachable = rules.EditorCandidates(s, host.Owned, null, host.CopyGroup).Select(c => c.CopyGroup).Distinct(StringComparer.Ordinal).Count();
                page.Lines.Add("Choose " + rules.Data.DeckSize + " cards from your collection, one copy of each: "
                    + string.Join(" and ", hero.Classes.Select(ClassWord)) + " cards and neutral cards of the Duels sets. "
                    + host.Name(s.Signature) + " is added to them.");
                bool enough = reachable >= rules.Data.DeckSize;
                if (!enough) page.Lines.Add("Your collection holds " + reachable + " of the " + rules.Data.DeckSize + " cards this hero needs. Choose another hero, or retire.");
                page.Row("duels.editor", "Build the deck", DuelsCommand.Editor, enabled: enough && host.EditorAvailable);
                page.Row("duels.suggest", "Use a suggested deck", DuelsCommand.Suggest, enabled: enough);
                break;
            }
            case DuelsPhase.PreMatch:
            {
                page.Lines.Add(host.Name(s.Hero) + " with " + host.Name(s.Power) + ". Record " + s.Wins + "-" + s.Losses
                    + " (12 wins or 3 losses end the run).");
                page.Lines.Add("Health " + DuelsRun.Health(rules.Data, s.Games) + ". Deck " + s.Deck.Count + " cards"
                    + (s.Passives.Count > 0 ? "; passives " + string.Join(", ", s.Passives.Select(host.Name)) : "") + ".");
                if (s.Opponent != null)
                    page.Lines.Add("Next opponent: " + host.Name(s.Opponent.Hero) + " with " + host.Name(s.Opponent.Power) + " (" + s.Opponent.Archetype + ").");
                page.Row("duels.fight", "Play game " + (s.Games + 1), DuelsCommand.Fight, enabled: s.Opponent != null);
                page.Row("duels.deck", "View deck", DuelsCommand.Deck);
                break;
            }
            case DuelsPhase.Offer:
            {
                var offer = s.OpenOffer;
                page.Header = header + (offer?.Kind == "bucket" ? ": choose a bucket" : ": choose a treasure");
                page.Lines.Add("Record " + s.Wins + "-" + s.Losses + ". After game " + s.Games + ", take " + OfferWords(offer?.Kind) + ".");
                if (offer != null)
                    for (int i = 0; i < offer.Options.Count; i++)
                    {
                        var option = offer.Options[i];
                        if (offer.Kind == "bucket")
                        {
                            page.Lines.Add(option.Title + ": " + string.Join(", ", option.Cards.Select(host.Name)) + ".");
                            page.Row("duels.take." + i, option.Title, DuelsCommand.Take, index: i);
                        }
                        else
                        {
                            page.Lines.Add(Described(host, option.Cards[0]));
                            page.Row("duels.take." + i, host.Name(option.Cards[0]), DuelsCommand.Take, index: i);
                        }
                    }
                page.Row("duels.deck", "View deck", DuelsCommand.Deck);
                break;
            }
            case DuelsPhase.Ended:
            {
                bool twelve = s.Wins >= rules.Data.MaxWins;
                page.Header = header + (twelve ? ": 12 wins!" : ": run complete");
                page.Lines.Add(host.Name(s.Hero) + " finished " + s.Wins + "-" + s.Losses + (twelve ? ", a 12-win run." : "."));
                page.Lines.Add(ModeName(view.Mode) + ": " + RecordLine(slot(view.Mode)?.Record, host.Name));
                page.Row("duels.newrun", "New run", DuelsCommand.NewRun);
                page.Row("duels.finish", host.Done, DuelsCommand.Finish);
                return page;
            }
        }
        page.Row("duels.retire", "Retire", DuelsCommand.Retire);
        page.Row("duels.back", host.Back, DuelsCommand.Back);
        return page;
    }

    internal static string ClassWord(string cls) => cls.Length == 0 ? cls : cls.Substring(0, 1) + cls.Substring(1).ToLowerInvariant().Replace("knight", " Knight").Replace("hunter", " Hunter");

    /// <summary>True when the row changes the saved run (the host commits it).</summary>
    internal static bool Saves(DuelsCommand command) =>
        command == DuelsCommand.Hero || command == DuelsCommand.Power || command == DuelsCommand.Signature || command == DuelsCommand.Suggest
        || command == DuelsCommand.Take || command == DuelsCommand.ConfirmRetire || command == DuelsCommand.NewRun || command == DuelsCommand.Finish
        || command == DuelsCommand.Mode || command == DuelsCommand.Back;

    /// <summary>
    /// Does what <paramref name="row"/> says to the mode's record <paramref name="slot"/> (inside the host's commit when
    /// <see cref="Saves"/>) and the view. Throws ArgumentException / InvalidOperationException for a refusal (the host shows it).
    /// </summary>
    internal static DuelsEffect Apply(DuelsRun rules, Func<int, DuelsModeRecord> slot, DuelsView view, DuelsRow row, DuelsHost host)
    {
        view.Message = null;
        var record = view.Mode == DuelsRun.Heroic || view.Mode == DuelsRun.Casual ? slot(view.Mode) : null;
        var s = record?.Run;
        switch (row.Command)
        {
            case DuelsCommand.Close: return DuelsEffect.Close;
            case DuelsCommand.Mode:
                view.Mode = row.Index; view.Deck = view.ConfirmRetire = false; view.DeckPage = 0;
                record = slot(view.Mode);
                if (record.Run == null) record.Run = rules.Start(view.Mode, host.NewSeed());
                return DuelsEffect.Refresh;
            case DuelsCommand.NewRun:
                record.Run = rules.Start(view.Mode, host.NewSeed());
                return DuelsEffect.Refresh;
            case DuelsCommand.Finish:
                record.Run = null; view.Mode = 0;
                return DuelsEffect.Refresh;
            case DuelsCommand.Hero: rules.PickHero(s, row.Arg); return DuelsEffect.Refresh;
            case DuelsCommand.Power: rules.PickPower(s, row.Arg); return DuelsEffect.Refresh;
            case DuelsCommand.Signature: rules.PickSignature(s, row.Arg); return DuelsEffect.Refresh;
            case DuelsCommand.Editor: return DuelsEffect.OpenEditor;
            case DuelsCommand.Suggest:
            {
                var deck = rules.SuggestDeck(s, host.Owned, new Random(unchecked((int)host.NewSeed())), host.CopyGroup)
                    ?? throw new InvalidOperationException("Your collection does not hold enough cards for this hero.");
                rules.SetStartingDeck(s, deck, host.Owned);
                return DuelsEffect.Refresh;
            }
            case DuelsCommand.Fight: return DuelsEffect.Fight;
            case DuelsCommand.Take: rules.Choose(s, row.Index); return DuelsEffect.Refresh;
            case DuelsCommand.Deck: view.Deck = true; view.DeckPage = 0; return DuelsEffect.Refresh;
            case DuelsCommand.Page: view.DeckPage = Math.Max(0, view.DeckPage + row.Index); return DuelsEffect.Refresh;
            case DuelsCommand.Retire: view.ConfirmRetire = true; return DuelsEffect.Refresh;
            case DuelsCommand.ConfirmRetire:
                view.ConfirmRetire = false;
                rules.Retire(s, record.Record);
                // A run with no game is dropped; a counted one shows its end page.
                if (s.Games == 0) { record.Run = null; view.Mode = 0; }
                return DuelsEffect.Refresh;
            case DuelsCommand.Back:
                if (view.ConfirmRetire) { view.ConfirmRetire = false; return DuelsEffect.Refresh; }
                if (view.Deck) { view.Deck = false; return DuelsEffect.Refresh; }
                if (s != null && rules.StepBack(s)) return DuelsEffect.Refresh;
                view.Mode = 0;
                return DuelsEffect.Refresh;
            default: throw new ArgumentException("Unknown Duels command " + row.Command + ".");
        }
    }

    /// <summary>Escape: one step back, or close on the mode choice.</summary>
    internal static DuelsRow EscapeRow(DuelsView view) =>
        view.Mode == 0 ? new DuelsRow { Command = DuelsCommand.Close } : new DuelsRow { Command = DuelsCommand.Back };
}

/// <summary>The Build Deck editor's rules for a Duels deck (NativeDungeonRunEditor's Duels session): the size, one copy of each
/// card (by copy group), and only the candidates (the owned Duels pool cards of the hero).</summary>
internal static class DuelsEditorRules
{
    internal const string CopyCode = "duels-copy", PoolCode = "duels-pool";

    /// <summary>Why adding <paramref name="clientId"/> to the slots is refused (a code, NativeDungeonRunText.BuildAddRefusal's
    /// words), with its engine id; (null, engine id) when legal.</summary>
    internal static (string Code, string EngineId) AddCode(DungeonRunEditor.EditorCards cards, IReadOnlyList<string> clientSlots, string clientId, int size)
    {
        if (clientSlots != null && clientSlots.Count >= size) return ("size", cards.Engine(clientId));
        string engine = cards.Engine(clientId);
        if (engine == null) return (PoolCode + " " + clientId, null);
        var list = cards.EngineList(clientSlots, out _);
        string group = cards.Group(engine);
        if (list.Any(id => string.Equals(cards.Group(id), group, StringComparison.Ordinal))) return (CopyCode + " " + engine, engine);
        return (null, engine);
    }

    /// <summary>Every reason the editor's deck is not ready: "size n of size", "duels-copy id" for a copy group held twice, and
    /// "duels-pool id" for a slot that is not a candidate.</summary>
    internal static IReadOnlyList<string> DoneReasons(DungeonRunEditor.EditorCards cards, IReadOnlyList<string> clientSlots, int size)
    {
        var reasons = new List<string>();
        var slots = clientSlots ?? new string[0];
        if (slots.Count != size) reasons.Add("size " + slots.Count + " of " + size);
        var list = cards.EngineList(slots, out var unmapped);
        foreach (var g in list.GroupBy(cards.Group, StringComparer.Ordinal).Where(g => g.Count() > 1)) reasons.Add(CopyCode + " " + g.First());
        reasons.AddRange(unmapped.Distinct(StringComparer.Ordinal).Select(id => PoolCode + " " + id));
        return reasons;
    }
}
