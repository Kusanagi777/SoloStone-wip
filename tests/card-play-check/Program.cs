// The automated card play check (docs/parity/play-check.md).
//
// For every collectible, implemented card (hero skins left out) it starts a fresh engine game, puts the card in the current
// player's hand and plays it once for each legal option the engine offers (every target, every Choose One branch; every later
// choice answered with its first option), each from a fresh copy of the setup. Then it ends turns, attacks with the card or
// activates it, and records one result per card: OK, EXCEPTION, NO_LEGAL_PLAY, NO_EFFECT (a heuristic), TIMEOUT or CRASH.
//
// The parent process runs the cards in child processes (--worker) and watches them: a card that takes too long is TIMEOUT,
// a card that kills its process (a stack overflow) is CRASH, and the next child resumes after it.
//
//   dotnet CardPlayCheck.dll [--out DIR] [--timeout SECONDS] [--only ID,ID] [--limit N]   the run (docs/parity by default)
//   dotnet CardPlayCheck.dll --one ID      one card's result, in this process
//   dotnet CardPlayCheck.dll --debug ID    one card's state digests: the play, then each scripted checkpoint against the control
//   dotnet CardPlayCheck.dll --text ID...  card text and play requirements, for triage (tests/card-play-check/triage.py)
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Decisions;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

internal static class Program
{
    private static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (args.Length > 0 && args[0] == "--worker") return Worker.Run(args);
        if (args.Length > 0 && args[0] == "--text")
        {
            foreach (var id in args.Skip(1)) { var c = Catalog.Get(id); Console.WriteLine(id + " | " + c.Type + " " + c.Cost + " | " + PlayCheck.Text(c) + " | " + string.Join(",", c.PlayRequirements.Select(kv => kv.Key + "=" + kv.Value))); }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--debug") { Debug.Run(args[1]); return 0; }
        if (args.Length > 0 && args[0] == "--one") { Console.WriteLine(PlayCheck.Check(Catalog.Get(args[1])).Line(args[1])); return 0; }
        return Parent.Run(args);
    }
}

internal static class Catalog
{
    internal static readonly HashSet<int> StandardSets = new() { 1946, 1952, 1957, 1980, 1988, 1994, 1637, 1941 };

    /// <summary>Every card the check covers, in a fixed order (set number, then id).</summary>
    internal static List<Card> Cards()
    {
        return SabberStoneCore.Model.Cards.All
            .Where(c => c.Collectible && c.Implemented && !c.Id.StartsWith("HERO_", StringComparison.Ordinal))
            .Where(c => c.Type is CardType.MINION or CardType.SPELL or CardType.WEAPON or CardType.HERO or CardType.LOCATION)
            .OrderBy(c => (int)c.Set).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
    }

    internal static Card Get(string id) => SabberStoneCore.Model.Cards.FromId(id) ?? throw new ArgumentException("unknown card " + id);
}

internal sealed class CardResult
{
    public string Result = "OK";
    public string Detail = "";
    public string Line(string id) => id + "\t" + Result + "\t" + Detail;
}

internal static class PlayCheck
{
    private static readonly string[] DeckIds = {
        "CS2_182", "CS2_231", "EX1_556", "CS2_120", "CS2_065", "CS2_146", "NEW1_023", "UNG_809",
        "CS2_106", "CS2_029", "CS2_023", "EX1_506", "CS2_171", "CS2_189", "CS2_172" };

    // Rank of each result: the worst option result is the card's.
    private static readonly string[] Rank = { "OK", "NO_EFFECT", "NO_LEGAL_PLAY", "EXCEPTION" };

    internal static int Seed(string id)
    {
        unchecked
        {
            uint h = 2166136261;
            foreach (char ch in id) { h ^= ch; h *= 16777619; }
            return (int)(h & 0x7FFFFFFF);
        }
    }

    private static readonly (string word, Race race)[] RaceWords = {
        ("Beast", Race.BEAST), ("Murloc", Race.MURLOC), ("Demon", Race.DEMON), ("Mech", Race.MECHANICAL),
        ("Elemental", Race.ELEMENTAL), ("Totem", Race.TOTEM), ("Pirate", Race.PIRATE), ("Dragon", Race.DRAGON),
        ("Undead", Race.UNDEAD), ("Naga", Race.NAGA), ("Quilboar", Race.QUILBOAR), ("Draenei", Race.DRAENEI) };
    private static readonly Dictionary<Race, string> RaceMinion = new();

    /// <summary>A plain collectible minion of one type: no text if there is one, else the shortest text.</summary>
    private static string PlainMinion(Race race)
    {
        if (RaceMinion.TryGetValue(race, out string id)) return id;
        id = SabberStoneCore.Model.Cards.All.Where(c => c.Collectible && c.Implemented && c.Type == CardType.MINION &&
                c.Races.Count == 1 && c.Races[0] == race && c.Cost <= 6)
            .OrderBy(c => Text(c).Length).ThenBy(c => c.Cost).ThenBy(c => c.Id, StringComparer.Ordinal).Select(c => c.Id).FirstOrDefault();
        RaceMinion[race] = id;
        return id;
    }

    /// <summary>The minion types the card's text names, as plain minions to put on both boards and in hand.</summary>
    private static List<string> RaceExtras(Card card)
    {
        string text = Text(card);
        return RaceWords.Where(r => Regex.IsMatch(text, @"\b" + r.word + @"(s|es)?\b", RegexOptions.IgnoreCase)).Select(r => PlainMinion(r.race))
            .Where(id => id != null && id != card.Id).Distinct().Take(2).ToList();
    }

    // Things a text names that the plain boards lack: (pattern, friendly board, enemy board).
    private static readonly (Regex pattern, string friendly, string enemy)[] Named = {
        (new Regex(@"Divine Shield", RegexOptions.IgnoreCase), "EX1_008", "EX1_008"),
        (new Regex(@"Silver Hand Recruit"), "CS2_101t", null),
        (new Regex(@"\bWisp\b"), "CS2_231", null),
        (new Regex(@"\bLegendary minion"), null, "EX1_014"),
        (new Regex(@"Deathrattle"), "EX1_096", "EX1_096"),
        (new Regex(@"Stealth"), "EX1_017", "EX1_017"),
    };

    private static (List<string> friendly, List<string> enemy) NamedExtras(Card card)
    {
        string text = Text(card);
        string rest = Regex.Replace(text, @"^(\s*(Taunt|Rush|Charge|Divine Shield|Lifesteal|Poisonous|Windfury|Stealth|Reborn|Tradeable)[.,]?)+", "");
        var f = new List<string>(); var e = new List<string>();
        foreach (var (pattern, friendly, enemy) in Named)
            if (pattern.IsMatch(rest)) { if (friendly != null && friendly != card.Id) f.Add(friendly); if (enemy != null && enemy != card.Id) e.Add(enemy); }
        return (f, e);
    }

    internal static Game Fixture(Card card, bool primed = false)
    {
        CardClass cls = card.Class is CardClass.NEUTRAL or CardClass.INVALID or CardClass.DREAM or CardClass.WHIZBANG
            ? CardClass.MAGE : card.Class;
        string text = Text(card);
        var races = RaceExtras(card);
        var named = NamedExtras(card);
        // The hand: the spells and the minion the scripted turns play, a named minion type, and the card itself last, so it is
        // the right-most card (Outcast). The opening draw comes before these.
        var hand = new List<string> { "CS2_029", "CS2_172", "EX1_621" };
        hand.AddRange(races.Take(1));
        if (Regex.IsMatch(text, @"\bCombo\b")) hand.Add("GAME_005");
        hand.Add(card.Id);
        var deck = DeckIds.Concat(DeckIds).Select(id => id == card.Id ? "CS2_182" : id).Select(Catalog.Get).ToList();
        var game = new Game(new GameConfig {
            Player1HeroClass = cls, Player2HeroClass = cls == CardClass.WARRIOR ? CardClass.MAGE : CardClass.WARRIOR,
            Player1Deck = deck, Player2Deck = Enumerable.Reverse(deck).ToList(),
            Player1StartingBoard = new[] { "CS2_182", "CS2_120" }.Concat(NamesTaunt(card) ? new[] { "CS2_121" } : Array.Empty<string>()).Concat(races).Concat(named.friendly).Concat(primed ? new[] { "EX1_096", "EX1_096" } : Array.Empty<string>()).Take(7).ToArray(),
            Player2StartingBoard = new[] { "CS2_182", NamesTaunt(card) ? "CS2_121" : "CS2_231", "CS2_186" }.Concat(races.Take(1)).Concat(named.enemy).Take(7).ToArray(),
            Player1StartingHand = hand, Player2StartingHand = new[] { "CS2_182", "CS2_029" },
            StartPlayer = 1, Shuffle = false, SkipMulligan = true, SkipCoin = true, RandomSeed = Seed(card.Id),
            History = false, Logging = false, FormatType = FormatType.FT_WILD, PoolFormat = GenerationFormat.Wild,
            EnableCorpses = true,
            Player2StartingWeapon = "CS2_106",
            Player1StartingWeapon = card.Type != CardType.WEAPON && Regex.IsMatch(text, @"\bweapon", RegexOptions.IgnoreCase) ? "CS2_106" : null,
        });
        game.StartGame();
        // The turn's draw lands after the starting hand: swap it with the card so the card is the right-most one.
        var turnDraw = game.Player1.HandZone[game.Player1.HandZone.Count - 1];
        var own = Source(game, card);
        if (own != null && turnDraw != own && HelperIds.Contains(turnDraw.Card.Id)) game.Player1.HandZone.Swap(turnDraw, own);
        // Eight crystals, so a card that gains crystals shows it; temporary mana pays for a dearer card.
        game.Player1.BaseMana = 8;
        game.Player2.BaseMana = 8;
        game.Player1.Hero.Damage = 4;
        game.Player2.Hero.Damage = 4;
        game.Player1[GameTag.CORPSES] = 10;
        if (Regex.IsMatch(text, @"Armor instead|[Ss]pend[^.]*Armor|for each Armor|your Armor|equal to your hero's Armor|have Armor|has Armor")) game.Player1.Hero.Armor = 5;
        if (Regex.IsMatch(text, @"\bFrozen\b") && game.Player2.BoardZone.Count > 2) game.Player2.BoardZone[2][GameTag.FROZEN] = 1;
        if (card.Type != CardType.LOCATION && Regex.IsMatch(text, @"\blocation", RegexOptions.IgnoreCase) && game.Player1.BoardZone.Count < 7)
            SabberStoneCore.Model.Entities.Entity.FromCard(game.Player1, Catalog.Get("CORE_REV_990"), zone: game.Player1.BoardZone);
        // A damaged minion on each side (the friendly one is the second, the enemy one the first).
        if (game.Player1.BoardZone.Count > 1) game.Player1.BoardZone[1].Damage = 1;
        if (game.Player2.BoardZone.Count > 0) game.Player2.BoardZone[0].Damage = 1;
        if (primed)
        {
            // For a card with no play in the plain setup: a friendly Deathrattle minion, a friendly Beast and an enemy minion
            // have died this turn (a second friendly Deathrattle minion lives), and an enemy and a friendly minion are Frozen.
            foreach (var dead in new[] { game.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "EX1_096"),
                         game.Player1.BoardZone.FirstOrDefault(m => m.Card.Id == "CS2_120"), game.Player2.BoardZone[1] })
                dead?.Destroy();
            game.DeathProcessingAndAuraUpdate();
            Settle(game);
            game.Player2.BoardZone.Last()[GameTag.FROZEN] = 1;
            game.Player1.BoardZone[0][GameTag.FROZEN] = 1;
        }
        var source = Source(game, card);
        if (source != null && source.Cost > 8) game.Player1.TemporaryMana = source.Cost - 8;
        if (hand.Contains("GAME_005"))
        {
            var coin = game.Player1.HandZone.FirstOrDefault(c => c.Card.Id == "GAME_005");
            var opt = Options(game).FirstOrDefault(o => o.TaskType == PlayerTaskType.PLAY_CARD && o.EntityId == coin?.Id);
            if (opt != null) Answer(game, opt);
        }
        return game;
    }

    /// <summary>The scripted turns after the play, the same in the control game: end turn; the opponent ends its turn; the
    /// player plays a minion and a spell at the enemy hero; the opponent plays a minion, a spell at the player's hero and
    /// attacks; checkpoints B (start of the player's second turn) and D (start of the third).</summary>
    internal static void Script(Game game, int self, Card card, Action<string, string> report)
    {
        // The card moving on (back to hand, to the graveyard, into the deck) counts too, against where it was at the start.
        string Zone() => game.IdEntityDic.TryGetValue(self, out var e) && e is IPlayable pl ? (pl.Zone?.Type.ToString() ?? "none") + (pl.Controller == game.Player1 ? "" : "-taken") : "gone";
        string baseline = Zone();
        void checkpoint(string key, string digest) => report(key, digest + (Zone() == baseline ? "" : " SELF moved to " + Zone()));
        EndTurn(game); EndTurn(game);
        if (game.State != State.RUNNING) return;
        checkpoint("B", Digest(game, self, card));
        Activity(game, game.Player1);
        if (game.State != State.RUNNING) return;
        checkpoint("B2", Digest(game, self, card));
        EndTurn(game);
        if (game.State != State.RUNNING) return;
        Activity(game, game.Player2);
        if (game.State == State.RUNNING)
        {
            // The opponent's strongest minion attacks, the player's hero if it can.
            var attack = Options(game).Where(o => o.TaskType == PlayerTaskType.MINION_ATTACK)
                .OrderBy(o => o.TargetId == game.Player1.Hero.Id ? 0 : 1)
                .ThenByDescending(o => game.IdEntityDic[o.EntityId] is Minion m ? m.AttackDamage : 0).FirstOrDefault();
            if (attack != null) Answer(game, attack);
        }
        if (game.State != State.RUNNING) return;
        checkpoint("C", Digest(game, self, card));
        EndTurn(game);
        if (game.State != State.RUNNING) return;
        checkpoint("D", Digest(game, self, card));
    }

    // The player: Circle of Healing, a Beast, Fireball on the enemy Yeti, the Hero Power. The opponent: a Yeti, Fireball on the player's
    // River Crocolisk, its Hero Power. So the scripted turns summon, cast, heal, damage and kill minions on both sides.
    private static void Activity(Game game, Controller player)
    {
        bool first = player == game.Player1;
        var plays = first ? new[] { ("EX1_621", (string)null), ("CS2_172", null), ("CS2_029", "CS2_182") }
            : new[] { ("CS2_182", (string)null), ("CS2_029", "CS2_120") };
        foreach (var (id, targetId) in plays)
        {
            if (game.State != State.RUNNING || game.CurrentPlayer != player) return;
            var entity = player.HandZone.FirstOrDefault(c => c.Card.Id == id);
            if (entity == null) continue;
            int preferred = player.Opponent.BoardZone.FirstOrDefault(m => m.Card.Id == targetId)?.Id ?? player.Opponent.Hero.Id;
            var option = Options(game).Where(o => o.TaskType == PlayerTaskType.PLAY_CARD && o.EntityId == entity.Id)
                .OrderBy(o => o.TargetId == preferred ? 0 : o.TargetId == player.Opponent.Hero.Id ? 1 : 2).ThenByDescending(o => o.ZonePosition).FirstOrDefault();
            if (option != null) Answer(game, option);
        }
        // Both use their Hero Power (Inspire, Hero Power triggers).
        if (game.State == State.RUNNING && game.CurrentPlayer == player)
        {
            var power = Options(game).Where(o => o.TaskType == PlayerTaskType.HERO_POWER)
                .OrderBy(o => o.TargetId == player.Opponent.Hero.Id ? 0 : 1).FirstOrDefault();
            if (power != null) Answer(game, power);
        }
    }

    /// <summary>True when the text names Taunt other than as the card's own keyword (the enemy board then has a Taunt minion).</summary>
    private static bool NamesTaunt(Card card)
    {
        string rest = Regex.Replace(Text(card), @"^(\s*(Taunt|Rush|Charge|Divine Shield|Lifesteal|Poisonous|Windfury|Stealth|Reborn)[.,]?)+", "");
        return Regex.IsMatch(rest, @"\bTaunt\b");
    }

    private static readonly HashSet<string> HelperIds = new(DeckIds.Concat(new[] { "CS2_029", "CS2_172", "EX1_621", "GAME_005" }));

    /// <summary>The card in hand; a card that changed in hand at the start of the game (Unidentified cards, Shifter Zerus)
    /// is the starting-hand card that is none of the helpers.</summary>
    internal static IPlayable Source(Game game, Card card)
    {
        var own = game.Player1.HandZone.FirstOrDefault(c => c.Card.Id == card.Id && c[GameTag.DISPLAYED_CREATOR] == 0);
        if (own != null) return own;
        var races = RaceExtras(card);
        return game.Player1.HandZone.Where(c => !HelperIds.Contains(c.Card.Id) && !races.Contains(c.Card.Id))
            .OrderBy(c => c.Id).FirstOrDefault();
    }

    private static PendingDecision OptionsDecision(Game game) =>
        game.GetPendingDecisions().FirstOrDefault(d => d.Kind == DecisionKind.Options);

    internal static IReadOnlyList<DecisionOption> Options(Game game) =>
        OptionsDecision(game)?.Options ?? Array.Empty<DecisionOption>();

    internal static void Answer(Game game, DecisionOption option)
    {
        var decision = OptionsDecision(game) ?? throw new InvalidOperationException("no options decision");
        if (!game.TryAnswer(new DecisionAnswer(decision.Id, decision.ControllerId, new[] { option.OptionId }), out string error))
            throw new RejectedException(option.TaskType + " rejected: " + error);
        Settle(game);
    }

    /// <summary>Answers every open choice (Discover, Choose, targets of a suspended effect) with its first option.</summary>
    internal static void Settle(Game game)
    {
        for (int step = 0; step < 40; step++)
        {
            if (game.State != State.RUNNING) return;
            var chooser = game.Player1.Choice != null ? game.Player1 : game.Player2.Choice != null ? game.Player2 : null;
            if (chooser == null) return;
            var decision = game.GetPendingDecisions().First(d => d.ControllerId == chooser.Id && d.Kind != DecisionKind.Options);
            var selector = game.GetSelectorAnswer();
            DecisionAnswer answer;
            if (selector != null) answer = selector;
            else
            {
                int choice = chooser.Choice.ChoiceAction == ChoiceAction.REWIND ? game.Rewind.KeepEntityId : chooser.Choice.Choices[0];
                int max = Math.Max(1, decision.MinSelections);
                var picks = decision.Kind == DecisionKind.Mulligan ? Array.Empty<int>() :
                    max == 1 ? new[] { choice } : chooser.Choice.Choices.Take(max).ToArray();
                answer = new DecisionAnswer(decision.Id, chooser.Id, picks);
            }
            if (!game.TryAnswer(answer, out string error)) throw new RejectedException("choice rejected: " + error);
        }
        throw new TimeoutException("choices did not settle after 40 answers");
    }

    internal static void EndTurn(Game game)
    {
        if (game.State != State.RUNNING) return;
        var end = Options(game).FirstOrDefault(o => o.TaskType == PlayerTaskType.END_TURN);
        if (end == null)
        {
            // An open choice or an autonomous turn: settle and look again.
            Settle(game);
            end = Options(game).FirstOrDefault(o => o.TaskType == PlayerTaskType.END_TURN);
            if (end == null) { if (game.State == State.RUNNING) throw new InvalidOperationException("no End Turn option"); return; }
        }
        Answer(game, end);
    }

    internal static string Text(Card card) =>
        Regex.Replace(Regex.Replace(card.Text ?? "", "<[^>]*>", ""), @"[\[\]\$#@]|\{\d\}", "").Replace("\n", " ").Replace('_', ' ').Trim().TrimStart('x');

    /// <summary>True when the card's text, minus keywords that are just tags, says it does something.</summary>
    internal static bool ExpectsEffect(Card card)
    {
        string text = Text(card);
        string rest = Regex.Replace(text, @"\b(Taunt|Charge|Rush|Divine Shield|Stealth|Windfury|Mega-Windfury|Lifesteal|Poisonous|" +
            @"Venomous|Reborn|Elusive|Echo|Magnetic|Tradeable|Immune|Can't attack heroes|Can't attack|Spell Damage \+\d+|Overload: \(\d+\)|" +
            @"Can't be targeted by spells or Hero Powers)\b[.,]?", "", RegexOptions.IgnoreCase);
        rest = Regex.Replace(rest, @"Costs? \(\d+\) less[^.]*\.?", "", RegexOptions.IgnoreCase);
        return Regex.IsMatch(rest, "[A-Za-z]{3,}");
    }

    internal static string Digest(Game game, int self, Card card, bool maskHeroHealth = false, bool selfAttackOnly = false, bool maskCorpses = false, bool selfHidden = false)
    {
        var sb = new StringBuilder();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            var h = p.Hero;
            sb.Append("P").Append(p.PlayerId).Append(" hero ").Append(h.Id == self ? "*" : h.Card.Id).Append(' ')
              .Append(maskHeroHealth ? "-" : h.Health.ToString()).Append('/').Append(maskHeroHealth ? "-" : h.Armor.ToString()).Append('/').Append(h.AttackDamage).Append(h.IsImmune ? "I" : "").Append(h.IsFrozen ? "F" : "")
              .Append(" ench").Append(h.AppliedEnchantments?.Count ?? 0).Append(" pench").Append(p.AppliedEnchantments?.Count ?? 0);
            sb.Append(" mana ").Append(p.BaseMana).Append(" ol").Append(p.OverloadOwed)
              .Append('/').Append(p.OverloadLocked).Append(" corpses ").Append(maskCorpses ? "-" : p[GameTag.CORPSES].ToString());
            var hp = h.HeroPower;
            if (hp != null) sb.Append(" hp ").Append(hp.Card.Id).Append(':').Append(hp.Cost).Append(hp.IsExhausted ? "x" : "");
            var w = h.Weapon;
            if (w != null && w.Id != self) sb.Append(" weapon ").Append(w.Card.Id).Append(':').Append(w.AttackDamage).Append('/').Append(w.Durability);
            sb.Append("\n board");
            foreach (var m in p.BoardZone)
            {
                if (m.Id == self) { if (!selfHidden) sb.Append(SelfDeviation(m, card, selfAttackOnly)); continue; }
                sb.Append(' ').Append(m.Card.Id).Append(':').Append(m.AttackDamage).Append('/').Append(m.Health).Append('/')
                  .Append(m.BaseHealth).Append(m.HasTaunt ? "T" : "").Append(m.HasDivineShield ? "D" : "").Append(m.HasStealth ? "S" : "")
                  .Append(m.IsFrozen ? "F" : "").Append(m.IsSilenced ? "Q" : "").Append(m.HasWindfury ? "W" : "")
                  .Append(m.HasLifeSteal ? "L" : "").Append(m.Poisonous ? "P" : "").Append(m.IsExhausted ? "x" : "").Append(m.HasCharge ? "C" : "").Append(m.IsRush ? "R" : "")
                  .Append(m.CantAttack ? "c" : "").Append(m.IsImmune ? "I" : "").Append(m[GameTag.SPELLPOWER] > 0 ? "sp" + m[GameTag.SPELLPOWER] : "").Append(m[GameTag.REBORN] > 0 ? "B" : "")
                  .Append(" e").Append(m.AppliedEnchantments?.Count ?? 0);
            }
            foreach (var l in p.BoardZone.GetLocations())
                if (l.Id != self) sb.Append(" loc ").Append(l.Card.Id).Append(':').Append(l[GameTag.HEALTH] - l[GameTag.DAMAGE]).Append(l[GameTag.EXHAUSTED] > 0 ? "x" : "");
            sb.Append("\n hand");
            foreach (var c in p.HandZone) if (c.Id != self) sb.Append(' ').Append(Short(c));
            sb.Append("\n deck ").Append(p.DeckZone.Count);
            foreach (var c in p.DeckZone) if (c.Id != self) sb.Append(' ').Append(Short(c));
            sb.Append("\n secrets");
            foreach (var c in p.SecretZone) if (c.Id != self) sb.Append(' ').Append(c.Card.Id);
            sb.Append("\n grave");
            foreach (var c in p.GraveyardZone) if (c.Id != self) sb.Append(' ').Append(c.Card.Id);
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private static string Short(IPlayable c) => c.Card.Id + ":" + c.Cost + (c is Minion m ? "/" + m.AttackDamage + "/" + m.Health
        : c is Weapon w ? "/" + w.AttackDamage + "/" + w.Durability : "") + ((c.AppliedEnchantments?.Count ?? 0) > 0 ? "e" + c.AppliedEnchantments.Count : "");

    private static string SelfDeviation(IPlayable entity, Card card, bool attackOnly)
    {
        if (entity is not Minion m) return "";
        var parts = new List<string>();
        if (m.Card.Id != card.Id) parts.Add("became " + m.Card.Id);
        if (attackOnly)
        {
            if (m.AttackDamage != card.ATK) parts.Add("atk " + m.AttackDamage);
            if (!card.Windfury && m.HasWindfury) parts.Add("windfury");
            if (m.IsFrozen) parts.Add("frozen");
            if (!card.Stealth && m.HasStealth) parts.Add("stealth");
            if (!card.DivineShield && m.HasDivineShield) parts.Add("shield");
            return parts.Count == 0 ? "" : " SELF[" + string.Join(",", parts) + "]";
        }
        if (m.AttackDamage != card.ATK || m.Health != card.Health) parts.Add($"{m.AttackDamage}/{m.Health}");
        if (m.HasTaunt != card.Taunt || m.HasDivineShield != card.DivineShield || m.HasStealth != card.Stealth || m.HasWindfury != card.Windfury
            || m.HasCharge != card.Charge || m.IsRush != card.Rush || m.CantAttack != card[GameTag.CANT_ATTACK] > 0
            || m.HasLifeSteal != card[GameTag.LIFESTEAL] > 0 || m.Poisonous != card[GameTag.POISONOUS] > 0 || m.IsImmune != card[GameTag.IMMUNE] > 0
            || (m[GameTag.REBORN] > 0) != (card[GameTag.REBORN] > 0) || m.IsFrozen || m[GameTag.SPELLPOWER] != card[GameTag.SPELLPOWER])
            parts.Add("keywords");
        if ((m.AppliedEnchantments?.Count ?? 0) > 0) parts.Add("ench" + m.AppliedEnchantments.Count);
        return parts.Count == 0 ? "" : " SELF[" + string.Join(",", parts) + "]";
    }

    private sealed class Outcome
    {
        public string Result = "OK";
        public string Detail = "";
        public bool Effect;
    }

    internal static CardResult Check(Card card)
    {
        var result = new CardResult();
        bool expects = ExpectsEffect(card);
        // Control run: the same setup, the card stays in hand, turns are ended the same way.
        var control = new Dictionary<string, string>();
        List<(int branch, int target)> keys;
        bool primed = false;
        try
        {
            var probe = Fixture(card);
            var probeSource = Source(probe, card);
            primed = probeSource != null && !Options(probe).Any(o => o.TaskType == PlayerTaskType.PLAY_CARD && o.EntityId == probeSource.Id);
            var game = Fixture(card, primed);
            var source = Source(game, card);
            if (source == null) return new CardResult { Result = "NO_LEGAL_PLAY", Detail = "card not in hand after setup" };
            keys = Options(game).Where(o => o.TaskType == PlayerTaskType.PLAY_CARD && o.EntityId == source.Id)
                .Select(o => (o.BranchIndex, o.TargetId)).Distinct().ToList();
            if (keys.Count == 0)
            {
                string why = source.Cost > game.Player1.RemainingMana ? $"cost {source.Cost} > mana {game.Player1.RemainingMana}" : "no play option offered";
                return new CardResult { Result = "NO_LEGAL_PLAY", Detail = why + (primed ? " (also after a death and a Freeze)" : "") };
            }
            int sid = source.Id;
            Script(game, sid, card, (k, d) => control[k] = d);
        }
        catch (Exception e)
        {
            return new CardResult { Result = "EXCEPTION", Detail = "setup: " + Describe(e) };
        }

        var outcomes = new List<(int branch, int target, Outcome o)>();
        foreach (var key in keys)
            outcomes.Add((key.branch, key.target, RunOption(card, primed, key.branch, key.target, control)));

        string worst = outcomes.Select(o => o.o.Result).OrderByDescending(r => Array.IndexOf(Rank, r)).First();
        if (worst != "OK")
        {
            var bad = outcomes.First(o => o.o.Result == worst);
            result.Result = worst;
            result.Detail = Label(bad.branch, bad.target) + bad.o.Detail;
            return result;
        }
        if (expects)
        {
            // NO_EFFECT when every option of some Choose One branch changed nothing.
            var dead = outcomes.GroupBy(o => o.branch).Where(g => g.All(o => !o.o.Effect)).Select(g => g.Key).ToList();
            if (dead.Count > 0)
            {
                result.Result = "NO_EFFECT";
                result.Detail = (dead.All(b => b <= 0) ? "" : "branches " + string.Join(",", dead) + ": ") +
                    $"no change after play, 4 turn ends and {Follow(card)} ({keys.Count} option(s))";
                return result;
            }
        }
        result.Detail = $"{keys.Count} option(s)" + (primed ? ", primed setup" : "") + (expects ? "" : ", text has no effect to check");
        return result;
    }

    private static string Follow(Card card) => card.Type switch
    {
        CardType.MINION => "an attack",
        CardType.WEAPON => "a hero attack",
        CardType.LOCATION => "an activation",
        CardType.HERO => "the hero power",
        _ => "nothing else",
    };

    private static string Label(int branch, int target) =>
        (branch > 0 ? "branch " + branch + " " : "") + (target > 0 ? "target#" + target + " " : "") + (branch > 0 || target > 0 ? ": " : "");

    private static Outcome RunOption(Card card, bool primed, int branch, int target, Dictionary<string, string> control)
    {
        var o = new Outcome();
        string stage = "setup";
        try
        {
            var game = Fixture(card, primed);
            var source = Source(game, card);
            int self = source.Id;
            var option = Options(game).Where(x => x.TaskType == PlayerTaskType.PLAY_CARD && x.EntityId == self &&
                x.BranchIndex == branch && x.TargetId == target).OrderByDescending(x => x.ZonePosition).FirstOrDefault();
            if (option == null) { o.Result = "NO_LEGAL_PLAY"; o.Detail = "option vanished on a fresh setup"; return o; }
            string before = Digest(game, self, card);
            int mana = game.Player1.RemainingMana - source.Cost;
            stage = "play";
            Answer(game, option);
            // A change of mana beyond the card's cost (Innervate, a refund) is an effect too.
            if (Digest(game, self, card) != before || game.Player1.RemainingMana != mana) o.Effect = true;
            stage = "scripted turns";
            Script(game, self, card, (k, d) => { if (!control.TryGetValue(k, out string c) || c != d) o.Effect = true; });
            if (game.State != State.RUNNING) { o.Effect = true; return o; }
            stage = "follow-up";
            var opts = Options(game);
            int enemy = game.Player2.Hero.Id;
            if (card.Type == CardType.MINION)
            {
                // The minion attacks (a minion it can kill if there is one, else the enemy hero), takes 1 damage and is
                // destroyed. Each step is compared with a copy of the game where the minion was silenced first, so the
                // difference is the minion's own text (attack triggers, Enrage, Deathrattles, auras).
                if (game.IdEntityDic[self] is Minion attacker)
                {
                    // Three attacks, each on its own copy of the game: the enemy hero, a minion it kills, a minion that survives.
                    var attacks = opts.Where(x => x.TaskType == PlayerTaskType.MINION_ATTACK && x.EntityId == self).ToList();
                    var picks = new[] {
                        attacks.FirstOrDefault(x => x.TargetId == enemy),
                        attacks.Where(x => game.IdEntityDic[x.TargetId] is Minion t && t.Health <= attacker.AttackDamage)
                            .OrderBy(x => ((Minion)game.IdEntityDic[x.TargetId]).Health).FirstOrDefault(),
                        attacks.FirstOrDefault(x => game.IdEntityDic[x.TargetId] is Minion t && t.Health > attacker.AttackDamage),
                    }.Where(x => x != null).Distinct().ToList();
                    if (picks.Count == 0 && attacks.Count > 0) picks.Add(attacks[0]);
                    foreach (var attack in picks)
                        if (TwinStep(game.CloneExact(), self, card, (g, m) =>
                            {
                                var same = Options(g).FirstOrDefault(x => x.TaskType == attack.TaskType && x.EntityId == attack.EntityId && x.TargetId == attack.TargetId);
                                if (same == null) return false;
                                Answer(g, same);
                                return true;
                            })) o.Effect = true;
                }
                stage = "damage";
                if (TwinStep(game, self, card, (g, m) => { m.TakeDamage(g.Player2.Hero, 1); g.DeathProcessingAndAuraUpdate(); Settle(g); return true; }))
                    o.Effect = true;
                stage = "destroy";
                if (TwinStep(game, self, card, (g, m) => { m.Destroy(); g.DeathProcessingAndAuraUpdate(); Settle(g); return true; }))
                    o.Effect = true;
            }
            else
            {
            DecisionOption follow = card.Type switch
            {
                CardType.WEAPON => opts.Where(x => x.TaskType == PlayerTaskType.HERO_ATTACK).OrderBy(x => x.TargetId == enemy ? 0 : 1).FirstOrDefault(),
                CardType.LOCATION => null,
                CardType.HERO => opts.FirstOrDefault(x => x.TaskType == PlayerTaskType.HERO_POWER),
                _ => null,
            };
            if (card.Type == CardType.LOCATION)
            {
                // Every activation the engine offers, each on its own copy of the game.
                foreach (var act in opts.Where(x => x.TaskType == PlayerTaskType.ACTIVATE_LOCATION && x.EntityId == self))
                {
                    var copy = game.CloneExact();
                    string pre = Digest(copy, self, card);
                    var same = Options(copy).FirstOrDefault(x => x.TaskType == act.TaskType && x.EntityId == act.EntityId && x.TargetId == act.TargetId);
                    if (same == null) continue;
                    Answer(copy, same);
                    if (copy.State != State.RUNNING || Digest(copy, self, card) != pre) o.Effect = true;
                }
            }
            if (follow != null)
            {
                bool attack = follow.TaskType is PlayerTaskType.MINION_ATTACK or PlayerTaskType.HERO_ATTACK;
                int power = !attack ? 0 : game.Player1.Hero.AttackDamage;
                int enemyLife = game.Player2.Hero.Health + game.Player2.Hero.Armor;
                string pre = Digest(game, self, card, attack);
                Answer(game, follow);
                if (game.State != State.RUNNING) o.Effect = true;
                else if (!attack) { if (Digest(game, self, card) != pre) o.Effect = true; }
                else if (follow.TargetId == enemy)
                {
                    // An attack on the enemy hero: anything beyond the hit itself is the card's own effect.
                    int lost = enemyLife - (game.Player2.Hero.Health + game.Player2.Hero.Armor);
                    if (lost != power || Digest(game, self, card, true) != pre) o.Effect = true;
                }
            }
            }
            stage = "final turn end";
            if (game.State == State.RUNNING) EndTurn(game);
        }
        catch (Exception e)
        {
            o.Result = "EXCEPTION";
            o.Detail = stage + ": " + Describe(e);
        }
        return o;
    }

    /// <summary>Runs a step on the game and on a copy where the minion was silenced first; true when they differ.</summary>
    private static bool TwinStep(Game game, int self, Card card, Func<Game, Minion, bool> step)
    {
        if (game.State != State.RUNNING || game.IdEntityDic[self] is not Minion real || real.Zone != game.Player1.BoardZone) return false;
        var twin = game.CloneExact();
        var quiet = (Minion)twin.IdEntityDic[self];
        quiet.Silence();
        twin.DeathProcessingAndAuraUpdate();
        if (!step(game, real)) return false;
        if (!step(twin, quiet)) return true;
        if (game.State != twin.State) return true;
        return game.State == State.RUNNING && Digest(game, self, card, selfAttackOnly: true) != Digest(twin, self, card, selfAttackOnly: true);
    }

    internal static string Describe(Exception e)
    {
        while (e is System.Reflection.TargetInvocationException or AggregateException && e.InnerException != null) e = e.InnerException;
        string frame = "?";
        var trace = new StackTrace(e, false);
        foreach (var f in trace.GetFrames() ?? Array.Empty<StackFrame>())
        {
            var m = f.GetMethod();
            if (m == null) continue;
            frame = (m.DeclaringType?.FullName ?? "?").Replace("SabberStoneCore.", "") + "." + m.Name;
            break;
        }
        string msg = Regex.Replace(e.Message ?? "", @"\s+", " ");
        if (msg.Length > 160) msg = msg[..160];
        return e.GetType().Name + " at " + frame + ": " + msg;
    }
}

internal sealed class RejectedException : Exception
{
    public RejectedException(string message) : base(message) { }
}

internal static class Worker
{
    // --worker START [ID,ID...]: checks the cards from index START on, one BEGIN and one RESULT line per card.
    internal static int Run(string[] args)
    {
        var cards = Catalog.Cards();
        int start = int.Parse(args[1]);
        var only = args.Length > 2 ? new HashSet<string>(args[2].Split(',')) : null;
        for (int i = start; i < cards.Count; i++)
        {
            var card = cards[i];
            if (only != null && !only.Contains(card.Id)) continue;
            Console.Out.WriteLine("BEGIN\t" + i);
            Console.Out.Flush();
            CardResult r;
            // A self-test of the watchdog: CARD_PLAY_CHECK_FAULT=crash:ID or hang:ID makes that card kill or stall its process.
            string fault = Environment.GetEnvironmentVariable("CARD_PLAY_CHECK_FAULT");
            if (fault == "crash:" + card.Id) Environment.FailFast("card play check fault self-test");
            if (fault == "hang:" + card.Id) Thread.Sleep(Timeout.Infinite);
            try { r = PlayCheck.Check(card); }
            catch (Exception e) { r = new CardResult { Result = "EXCEPTION", Detail = "harness: " + PlayCheck.Describe(e) }; }
            Console.Out.WriteLine("RESULT\t" + i + "\t" + r.Result + "\t" + r.Detail.Replace('\t', ' '));
            Console.Out.Flush();
        }
        Console.Out.WriteLine("DONE");
        Console.Out.Flush();
        return 0;
    }
}

internal static class Parent
{
    internal static int Run(string[] args)
    {
        string outDir = "docs/parity";
        int timeout = 30;
        string only = null;
        int limit = int.MaxValue;
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out": outDir = args[++i]; break;
                case "--timeout": timeout = int.Parse(args[++i]); break;
                case "--only": only = args[++i]; break;
                case "--limit": limit = int.Parse(args[++i]); break;
                default: Console.Error.WriteLine("unknown argument " + args[i]); return 2;
            }
        }
        var clock = Stopwatch.StartNew();
        var cards = Catalog.Cards();
        int count = Math.Min(limit, cards.Count);
        var results = new Dictionary<int, CardResult>();
        int next = 0;
        while (next < count)
        {
            var psi = new ProcessStartInfo { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            string self = typeof(Program).Assembly.Location;
            string host = Environment.ProcessPath;
            if (Path.GetFileNameWithoutExtension(host) == "dotnet") { psi.FileName = host; psi.ArgumentList.Add(self); }
            else psi.FileName = host;
            psi.ArgumentList.Add("--worker");
            psi.ArgumentList.Add(next.ToString());
            if (only != null) psi.ArgumentList.Add(only);
            using var proc = Process.Start(psi);
            proc.ErrorDataReceived += (_, _) => { };
            proc.BeginErrorReadLine();
            var lines = new System.Collections.Concurrent.BlockingCollection<string>();
            var reader = new Thread(() => { string l; while ((l = proc.StandardOutput.ReadLine()) != null) lines.Add(l); lines.CompleteAdding(); }) { IsBackground = true };
            reader.Start();
            int current = -1;
            bool done = false;
            while (true)
            {
                // The child loads the card data before its first card: give that start more time.
                if (!lines.TryTake(out string line, TimeSpan.FromSeconds(current < 0 ? Math.Max(timeout, 120) : timeout)))
                {
                    if (lines.IsCompleted) break;
                    // No line for too long: the card in progress is TIMEOUT.
                    try { proc.Kill(true); } catch { }
                    proc.WaitForExit();
                    if (current >= 0) results[current] = new CardResult { Result = "TIMEOUT", Detail = $"no result after {timeout} s" };
                    break;
                }
                var parts = line.Split('\t');
                if (parts[0] == "BEGIN") { current = int.Parse(parts[1]); if (current >= count) { try { proc.Kill(true); } catch { } done = true; break; } }
                else if (parts[0] == "RESULT")
                {
                    int idx = int.Parse(parts[1]);
                    results[idx] = new CardResult { Result = parts[2], Detail = parts.Length > 3 ? parts[3] : "" };
                    current = -1;
                    next = idx + 1;
                    if (results.Count % 250 == 0) Console.Error.WriteLine($"{results.Count} cards, {clock.Elapsed:mm\\:ss}");
                }
                else if (parts[0] == "DONE") { done = true; break; }
            }
            if (!proc.HasExited) proc.WaitForExit(10000);
            if (done) break;
            if (current >= 0)
            {
                if (!results.ContainsKey(current))
                    results[current] = new CardResult { Result = "CRASH", Detail = "the process died (exit " + (proc.HasExited ? proc.ExitCode.ToString() : "?") + ")" };
                next = current + 1;
            }
            else if (lines.IsCompleted && !done)
            {
                Console.Error.WriteLine("worker exited without a card in progress; stopping");
                break;
            }
        }
        clock.Stop();
        Report.Write(outDir, cards, count, results, clock.Elapsed, only != null);
        Console.Error.WriteLine($"done: {results.Count} cards in {clock.Elapsed}");
        return 0;
    }
}

internal static class Report
{
    internal static readonly string[] Order = { "OK", "NO_EFFECT", "NO_LEGAL_PLAY", "EXCEPTION", "TIMEOUT", "CRASH" };

    internal static void Write(string outDir, List<Card> cards, int count, Dictionary<int, CardResult> results, TimeSpan elapsed, bool partial)
    {
        Directory.CreateDirectory(outDir);
        var tsv = new StringBuilder("id\tset\tname\tresult\tdetail\n");
        var rows = new List<(Card card, CardResult r)>();
        for (int i = 0; i < count; i++)
        {
            if (!results.TryGetValue(i, out var r)) continue;
            rows.Add((cards[i], r));
            tsv.Append(cards[i].Id).Append('\t').Append(cards[i].Set).Append('\t').Append(Clean(cards[i].Name)).Append('\t')
               .Append(r.Result).Append('\t').Append(Clean(r.Detail)).Append('\n');
        }
        File.WriteAllText(Path.Combine(outDir, partial ? "play-check.partial.tsv" : "play-check.tsv"), tsv.ToString());
        var md = new StringBuilder();
        md.Append(Intro);
        md.Append("## Counts by set and result\n\n");
        md.Append($"Run on {rows.Count} cards in {elapsed:hh\\:mm\\:ss} (one thread; the cards run in a child process, and a new one resumes after a crash or a timeout).\n\n");
        md.Append("| set | number | cards |");
        foreach (var o in Order) md.Append(' ').Append(o).Append(" |");
        md.Append("\n|---|---:|---:|").Append(string.Concat(Order.Select(_ => "---:|"))).Append('\n');
        void Total(string label, IEnumerable<(Card card, CardResult r)> set)
        {
            var list = set.ToList();
            md.Append("| **").Append(label).Append("** | | ").Append(list.Count).Append(" |");
            foreach (var o in Order) md.Append(' ').Append(list.Count(r => r.r.Result == o)).Append(" |");
            md.Append('\n');
        }
        Total("All", rows);
        Total("Standard", rows.Where(r => Catalog.StandardSets.Contains((int)r.card.Set)));
        Total("Wild only", rows.Where(r => !Catalog.StandardSets.Contains((int)r.card.Set)));
        foreach (var g in rows.GroupBy(r => r.card.Set).OrderBy(g => (int)g.Key))
        {
            md.Append("| ").Append(g.Key).Append(Catalog.StandardSets.Contains((int)g.Key) ? " (Standard)" : "").Append(" | ")
              .Append((int)g.Key).Append(" | ").Append(g.Count()).Append(" |");
            foreach (var o in Order) md.Append(' ').Append(g.Count(r => r.r.Result == o)).Append(" |");
            md.Append('\n');
        }
        md.Append("\n").Append(TriageMarker).Append("\n");
        string mdPath = Path.Combine(outDir, partial ? "play-check.partial.md" : "play-check.md");
        // Keep the triage section tests/card-play-check/triage.py wrote below the marker.
        if (File.Exists(mdPath))
        {
            string old = File.ReadAllText(mdPath);
            int at = old.IndexOf(TriageMarker, StringComparison.Ordinal);
            if (at >= 0) { md.Length -= TriageMarker.Length + 1; md.Append(old[at..]); }
        }
        File.WriteAllText(mdPath, md.ToString());
    }

    internal const string TriageMarker = "<!-- triage: written by tests/card-play-check/triage.py -->";

    private const string Intro = @"# Card play check

An automated check of every collectible card the engine implements, 7,538 cards (the 39 collectible hero skins, the
`HERO_` cards, left out): each card is
played on the real engine and the result says whether it crashed, faulted, could not be played, or visibly did nothing its
text says. It is the automated tier of the card-parity audit; it does not replace a card-by-card review. The results per
card are in [play-check.tsv](play-check.tsv) (id, set, name, result, detail); the Wild cards that look like real card
problems are in [wild-flagged.tsv](wild-flagged.tsv), and the sorting of every Wild card that was not OK in
[wild-triage.tsv](wild-triage.tsv).

## How to run it

```
dotnet build tests/card-play-check/CardPlayCheck.csproj -c Release
dotnet tests/card-play-check/bin/Release/net10.0/CardPlayCheck.dll            # writes docs/parity/play-check.tsv and .md
python3 -I tests/card-play-check/triage.py                                     # writes wild-triage.tsv, wild-flagged.tsv and the triage section below
```

`--only ID,ID` checks some cards (written to `play-check.partial.*`), `--one ID` prints one card's result, `--debug ID` its
state digests, `--timeout S` sets the per-card watchdog (30 s). The run is single-threaded and deterministic (a fixed seed
per card id) and takes about two minutes. It is not a `tests/run.py` suite: its output is a report, not a pass or fail.
`CARD_PLAY_CHECK_FAULT=crash:ID` or `hang:ID` makes that card kill or stall its process, a self-test of the watchdog
(the card is then `CRASH` or `TIMEOUT` and the run goes on with the next card).

## What it does

- **Setup.** A fresh Wild game with corpses enabled: the player has the card's class (Mage for a neutral card), 8 mana
  crystals (temporary mana pays for a dearer card), 10 corpses, 26 Health; the opponent is a Warrior (Mage when the card is
  a Warrior card) with a Fiery War Axe and 26 Health. Friendly board: Chillwind Yeti and a damaged River Crocolisk; enemy
  board: a damaged Yeti, a Wisp and a War Golem. The hand holds the opening draw, Fireball, Bloodfen Raptor, Circle of
  Healing and the card, right-most (Outcast). Decks are 30 plain cards of every type, the opponent's in reverse order.
  The text adds what it names: a plain minion of each minion type it names (both boards and hand), a Divine Shield,
  Deathrattle, Stealth or Taunt minion, a Silver Hand Recruit, a Wisp, an enemy Legendary, a friendly location, a weapon
  for the player, Armor for a card that spends Armor, a Frozen enemy, the Coin played first for Combo. A card with no
  legal play in that setup is tried again after a friendly Deathrattle minion, a friendly Beast and an enemy minion died
  and a minion on each side was Frozen (`primed setup` in the detail).
- **Play.** One fresh game for each legal option the engine offers for the card: every target and every Choose One
  branch (the right-most board position). Every choice after that (Discover, Adapt, choose a card) takes its first option.
- **Scripted turns,** the same in a control game where the card stays in hand: the turn ends; the opponent ends its turn;
  the player casts Circle of Healing, plays the Raptor, casts Fireball at the enemy Yeti and uses the Hero Power; the
  opponent plays a Yeti, casts Fireball at the River Crocolisk, uses its Hero Power and attacks with its strongest minion;
  the turn passes back. So start and end of turn, Dormant timers, summons, spells, heals, deaths and attacks happen.
- **Follow-up.** A minion attacks (the enemy hero, a minion it kills, a minion that survives), takes 1 damage and is
  destroyed, each step compared with a copy of the game where the minion was silenced first, so the difference is the
  minion's own text. A weapon attacks the enemy hero, a location is activated once per offered target, a hero card uses
  its new Hero Power. Then one more turn ends.

## Results

- `OK`: no exception, and the card changed the game (or its text, minus keywords that are just tags such as Taunt,
  Rush, Divine Shield or Spell Damage, has no effect to check).
- `EXCEPTION`: the engine threw (type, first frame, message, and the stage: setup, play, scripted turns, follow-up).
- `NO_LEGAL_PLAY`: the engine offers no way to play the card, also in the primed setup.
- `NO_EFFECT`: the card's text says it does something but nothing changed: a digest of both heroes (Health, Armor,
  Attack, Frozen, Immune), mana crystals and Overload, corpses, Hero Powers and their cost, weapons, every minion (stats,
  keywords, enchantment count), locations, hands and decks (card, cost, stats), secrets and graveyards, and where the card
  itself is, matched against the state before the play, against the control game at each scripted checkpoint, and against
  the silenced copy in the follow-up. When a Choose One branch changed nothing on all its targets, the detail names it.
- `TIMEOUT` (no result within the watchdog time) and `CRASH` (the card killed its process, a stack overflow) are found by
  the parent process, which then resumes with the next card in a new child process.

## Limits

- `NO_EFFECT` is a heuristic. A card whose effect needs something the setup lacks (a condition, a Secret, a Quest's
  progress, a card type in deck, a trigger on an event the script does not make, a later turn, a random roll) shows as
  `NO_EFFECT` while it is right, and the digest does not see everything (temporary mana, maximum mana, controller tags,
  the targeting rules, a weapon's keywords, a C'Thun buff). The triage below sorts those out.
- An `OK` does not mean the card is right: only that it did something, without an exception. Numbers, targets and
  timing are not compared with the card text; that is the card-by-card review's job.
- Every choice takes its first option, every play the right-most position, and Shatter cards play their first half.
- A card that transforms in hand into a helper card of the setup (Chameleos, Shapeshifter, Disguised K'thir) is not found
  in hand and shows as `NO_LEGAL_PLAY`.

";

    private static string Clean(string s) => Regex.Replace(s ?? "", @"[\t\r\n]+", " ").Trim();
}

internal static class Debug
{
    // --debug ID: the digests of the play, for a look at one card.
    internal static void Run(string id)
    {
        var card = Catalog.Get(id);
        var game = PlayCheck.Fixture(card);
        var source = PlayCheck.Source(game, card);
        Console.WriteLine("source " + source?.Card.Id + " cost " + source?.Cost + " mana " + game.Player1.RemainingMana);
        var opt = PlayCheck.Options(game).FirstOrDefault(o => o.TaskType == PlayerTaskType.PLAY_CARD && o.EntityId == source.Id);
        Console.WriteLine(PlayCheck.Digest(game, source.Id, card));
        PlayCheck.Answer(game, opt);
        Console.WriteLine("---- after play, mana " + game.Player1.RemainingMana);
        Console.WriteLine(PlayCheck.Digest(game, source.Id, card));
        var control = PlayCheck.Fixture(card);
        var cs = PlayCheck.Source(control, card);
        var marks = new Dictionary<string, string>();
        PlayCheck.Script(control, cs.Id, card, (k, d) => marks[k] = d);
        PlayCheck.Script(game, source.Id, card, (k, d) =>
        {
            if (marks.TryGetValue(k, out var c) && c == d) { Console.WriteLine("== " + k + " same\n" + d); return; }
            Console.WriteLine("== " + k + " test:\n" + d + "\n== control:\n" + (c ?? "(none)"));
        });
    }
}
