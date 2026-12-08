using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// Group "tombs-jythiros" (plan Task 18, owner 2026-12-07 Q14: Jythiros in): Riddle of the Sphinx (ULDA_BOSS_58p) in a run fight.
// TJ1 right after the boss's turn-start draw the riddle offers copies of the boss's hand cards it can pay for this turn (the drawn
//     card included), in hand order, each naming the hand card it shows;
// TJ2 the guess is a decision of the run player while the boss is the current player (GetPendingDecisions, TryAnswer); the
//     answer records the guessed hand card on the power;
// TJ3 a right guess counters the boss's card whatever its type (spell, minion, weapon, hero, location): the Mana is spent and
//     nothing of the card resolves; a wrong guess changes nothing, and the next riddle clears the guess;
// TJ4 the shown cards stay playable (the wiki: the boss need not play one), and the offer reads the Cost with its modifiers and
//     the Mana after Overload, and shows that Cost on its copies (owner 2026-12-07 A7);
// TJ5 games of Jythiros's Normal deck with LocalBot on both sides, the riddle answered off turn as the run harness does, end
//     without a fault.
internal static partial class TombsRetailProof
{
    private const string Riddle = "ULDA_BOSS_58p", Jythiros = "ULDA_BOSS_58h", Axe = "CS2_106", Spoiled = "ULDA_BOSS_43e1";

    // A run fight against Jythiros: the run player (player 1, Mage, Yetis) and the boss (player 2, `bossDeck`, default Wisps); the
    // boss's hand is emptied and `hand` put in it during the run player's first turn, the boss's Mana set to reach `mana` on its
    // turn (Overload `overload` owed), then the run player ends its turn: the boss draws and the riddle is asked.
    private static Game Riddled(IEnumerable<string> hand, int mana = 10, int overload = 0, IEnumerable<string> bossDeck = null, int seed = 7,
        Action<Controller> prepare = null)
    {
        var plan = new RunMatchPlan
        {
            PlayerHero = Cards.FromId("HERO_08"), PlayerHeroPowerId = "CS2_034", PlayerDeck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList(),
            BossHero = Cards.FromId(Jythiros), BossHeroPowerId = Riddle, BossHealth = 30,
            BossDeck = (bossDeck ?? Enumerable.Repeat(Wisp, 30)).Select(Cards.FromId).ToList(),
            EncounterId = "proof", EncounterDeck = true,
        };
        var cfg = new GameConfig { RandomSeed = seed, Shuffle = false, SkipMulligan = false, History = true, Logging = false, FormatType = FormatType.FT_WILD };
        DungeonRunSetup.Configure(cfg, plan);
        var g = new Game(cfg);
        g.StartGame();
        DungeonRunSetup.ApplyAfterStart(g, plan);
        g.Process(ChooseTask.Mulligan(g.Player1, new List<int>()));
        g.Process(ChooseTask.Mulligan(g.Player2, new List<int>()));
        g.MainBegin();
        Check(g.CurrentPlayer == g.Player1 && g.Player2.Hero.HeroPower.Card.Id == Riddle, "fixture: the run player starts against Riddle of the Sphinx");
        var boss = g.Player2;
        foreach (var p in boss.HandZone.ToArray()) boss.SetasideZone.Add(boss.HandZone.Remove(p));
        foreach (string id in hand) InHand(boss, id);
        prepare?.Invoke(boss);
        boss.BaseMana = mana - 1; boss.UsedMana = 0; boss.TemporaryMana = 0; boss.OverloadLocked = 0; boss.OverloadOwed = overload;
        End(g);
        Check(g.CurrentPlayer == boss && boss.BaseMana == mana, "fixture: the boss's turn with " + mana + " Mana (" + boss.BaseMana + ")");
        return g;
    }

    // The riddle's offers: the copies' cards and the hand cards they name.
    private static List<(string Card, int Names)> Offers(Game g) => g.Player1.Choice?.Choices
        .Select(id => (g.IdEntityDic[id].Card.Id, g.IdEntityDic[id][GameTag.TAG_SCRIPT_DATA_NUM_1])).ToList() ?? new List<(string, int)>();

    // The run player answers the riddle with the offer that shows `card`, through the decision boundary.
    private static void Guess(Game g, IPlayable card)
    {
        var decision = g.GetPendingDecisions().Single(d => d.ControllerId == g.Player1.Id);
        int copy = g.Player1.Choice.Choices.First(id => g.IdEntityDic[id][GameTag.TAG_SCRIPT_DATA_NUM_1] == card.Id);
        Check(g.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, new[] { copy }), out var why), "answer refused: " + why);
    }

    private static void BossPlays(Game g, IPlayable card)
    {
        var task = g.Player2.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == card.Id);
        Check(task != null, "the boss cannot play " + card.Card.Id);
        Check(g.Process(task), "the boss's play of " + card.Card.Id + " was refused");
    }

    private static Card FirstOf(CardType type) => Cards.All.Where(c => c.Collectible && c.Implemented && c.Type == type && c.Cost <= 10)
        .OrderBy(c => c.Id, StringComparer.Ordinal).First();

    [GroupProof("tombs-jythiros")]
    internal static void JythirosRiddle()
    {
        Failures.Clear();
        Case("TJ1 the riddle shows the hand cards the boss can pay for, the drawn card included, each naming its hand card", () =>
        {
            var g = Riddled(new[] { Yeti, Missiles, Golem, Axe }, mana: 4);
            var boss = g.Player2;
            Check(boss.HandZone.Count == 5 && boss.HandZone[4].Card.Id == Wisp, "the boss did not draw its Wisp: " + string.Join(",", boss.HandZone.Select(p => p.Card.Id)));
            var want = boss.HandZone.Where(p => p.Card.Id != Golem).ToList();
            var offers = Offers(g);
            Check(offers.Select(o => o.Card).SequenceEqual(want.Select(p => p.Card.Id)) && offers.Select(o => o.Names).SequenceEqual(want.Select(p => p.Id)),
                "offers " + string.Join(",", offers.Select(o => o.Card + "=" + o.Names)) + ", hand " + string.Join(",", boss.HandZone.Select(p => p.Card.Id + "=" + p.Id)));
            Check(g.Player1.Choice.SourceId == boss.Hero.HeroPower.Id && g.Player1.Choice.Choices.All(id => g.IdEntityDic[id].Zone == g.Player1.SetasideZone),
                "the offers are not set-aside copies of the power's choice");
        });
        Case("TJ1b no card the boss can pay for: no riddle", () =>
        {
            var g = Riddled(new[] { Golem }, mana: 4, bossDeck: Enumerable.Repeat(Golem, 30));
            Check(g.Player1.Choice == null && EncounterRules.RiddleGuess(g.Player2) == 0, "a riddle with nothing payable");
        });
        Case("TJ2 the guess is the run player's decision on the boss's turn; the answer marks the guessed card", () =>
        {
            var g = Riddled(new[] { Yeti, Missiles });
            var pending = g.GetPendingDecisions();
            Check(g.CurrentPlayer == g.Player2 && pending.Count == 1 && pending[0].ControllerId == g.Player1.Id
                && pending[0].Kind == SabberStoneCore.Model.Decisions.DecisionKind.GeneralChoice, "pending " + string.Join(",", pending.Select(d => d.ControllerId + ":" + d.Kind)));
            var yeti = g.Player2.HandZone.First(p => p.Card.Id == Yeti);
            Guess(g, yeti);
            Check(g.Player1.Choice == null && EncounterRules.RiddleGuess(g.Player2) == yeti.Id && g.CurrentPlayer == g.Player2, "guess " + EncounterRules.RiddleGuess(g.Player2));
        });
        Case("TJ3 a right guess counters a spell: Mana spent, no damage", () =>
        {
            var g = Riddled(new[] { Missiles });
            var spell = g.Player2.HandZone.First(p => p.Card.Id == Missiles);
            Guess(g, spell);
            int health = g.Player1.Hero.Health;
            BossPlays(g, spell);
            Check(g.Player1.Hero.Health == health && g.Player2.UsedMana == 1 && spell.Zone == g.Player2.GraveyardZone && EncounterRules.RiddleGuess(g.Player2) == 0,
                "Health " + g.Player1.Hero.Health + "/" + health + ", Mana " + g.Player2.UsedMana + ", zone " + spell.Zone?.Type);
        });
        Case("TJ3 a right guess counters a minion: never summoned, Mana spent", () =>
        {
            var g = Riddled(new[] { Yeti });
            var yeti = g.Player2.HandZone.First(p => p.Card.Id == Yeti);
            Guess(g, yeti);
            BossPlays(g, yeti);
            Check(g.Player2.BoardZone.Count == 0 && yeti.Zone == g.Player2.SetasideZone && g.Player2.UsedMana == 4, "board " + g.Player2.BoardZone.Count + ", zone " + yeti.Zone?.Type);
        });
        Case("TJ3 a right guess counters a weapon: never equipped", () =>
        {
            var g = Riddled(new[] { Axe });
            var axe = g.Player2.HandZone.First(p => p.Card.Id == Axe);
            Guess(g, axe);
            BossPlays(g, axe);
            Check(g.Player2.Hero.Weapon == null && axe.Zone == g.Player2.SetasideZone && g.Player2.UsedMana == 3, "weapon " + g.Player2.Hero.Weapon?.Card.Id + ", zone " + axe.Zone?.Type);
        });
        Case("TJ3 a right guess counters a hero card: the boss stays Jythiros", () =>
        {
            var hero = FirstOf(CardType.HERO);
            var g = Riddled(new[] { hero.Id });
            var card = g.Player2.HandZone.First(p => p.Card.Id == hero.Id);
            Guess(g, card);
            BossPlays(g, card);
            Check(g.Player2.Hero.Card.Id == Jythiros && g.Player2.Hero.HeroPower.Card.Id == Riddle && card.Zone == g.Player2.SetasideZone && g.Player2.UsedMana == card.Cost,
                hero.Id + ": hero " + g.Player2.Hero.Card.Id + ", zone " + card.Zone?.Type);
        });
        Case("TJ3 a right guess counters a location: never placed", () =>
        {
            var location = FirstOf(CardType.LOCATION);
            var g = Riddled(new[] { location.Id });
            var card = g.Player2.HandZone.First(p => p.Card.Id == location.Id);
            Guess(g, card);
            BossPlays(g, card);
            Check(g.Player2.BoardZone.Count == 0 && card.Zone == g.Player2.SetasideZone, location.Id + ": board " + g.Player2.BoardZone.Count + ", zone " + card.Zone?.Type);
        });
        Case("TJ3 a wrong guess changes nothing; the next riddle clears the guess", () =>
        {
            var g = Riddled(new[] { Yeti, Missiles });
            var yeti = g.Player2.HandZone.First(p => p.Card.Id == Yeti);
            var spell = g.Player2.HandZone.First(p => p.Card.Id == Missiles);
            Guess(g, yeti);
            int health = g.Player1.Hero.Health;
            BossPlays(g, spell);
            Check(g.Player1.Hero.Health == health - 3 && EncounterRules.RiddleGuess(g.Player2) == yeti.Id, "Missiles dealt " + (health - g.Player1.Hero.Health));
            End(g);
            End(g);
            Check(g.CurrentPlayer == g.Player2 && EncounterRules.RiddleGuess(g.Player2) == 0 && g.Player1.Choice != null, "the next boss turn kept the old guess or asked no riddle");
        });
        Case("TJ4 an unguessed shown card plays as usual (the boss may play any shown card)", () =>
        {
            var g = Riddled(new[] { Yeti, Missiles });
            var yeti = g.Player2.HandZone.First(p => p.Card.Id == Yeti);
            Guess(g, g.Player2.HandZone.First(p => p.Card.Id == Missiles));
            BossPlays(g, yeti);
            Check(g.Player2.BoardZone.Count == 1 && g.Player2.BoardZone[0] == yeti, "board " + g.Player2.BoardZone.Count);
        });
        Case("TJ4 the offer reads Overload and cost modifiers", () =>
        {
            // 4 Mana, 2 locked by Overload: Missiles (1) is shown, Yeti (4) is not; a Yeti made 2 cheaper (Spoiled) is.
            var g = Riddled(new[] { Yeti, Missiles, Yeti }, mana: 4, overload: 2, prepare: boss =>
            {
                var cheap = boss.HandZone[2];
                Generic.AddEnchantmentBlock(boss.Game, Cards.FromId(Spoiled), boss.Hero, cheap);
            });
            var boss = g.Player2;
            Check(boss.RemainingMana == 2 && boss.HandZone[2].Cost == 2, "Mana " + boss.RemainingMana + ", cheap Yeti " + boss.HandZone[2].Cost);
            var offers = Offers(g);
            Check(offers.Select(o => o.Names).SequenceEqual(new[] { boss.HandZone[1].Id, boss.HandZone[2].Id, boss.HandZone[3].Id }),
                "offers " + string.Join(",", offers.Select(o => o.Card + "=" + o.Names)));
            var shown = g.Player1.Choice.Choices.Select(id => (IPlayable)g.IdEntityDic[id]).ToList();
            Check(shown.All(o => o.Cost == ((IPlayable)g.IdEntityDic[o[GameTag.TAG_SCRIPT_DATA_NUM_1]]).Cost) && shown[1].Cost == 2,
                "A7: the copies show " + string.Join(",", shown.Select(o => o.Card.Id + "@" + o.Cost)));
        });
        Case("TJ5 games against Jythiros's Normal deck, LocalBot on both sides, the riddle answered off turn: no fault", () =>
        {
            var deck = new[] { "DAL_354", "AT_037", "ULD_134", "ULD_430", "KAR_076", "DAL_578", "ULD_216", "UNG_015", "ULD_268", "DAL_721",
                "ULD_186", "DAL_415", "KAR_073", "ULD_158", "ULD_161", "ULD_195", "ULD_708", "ULD_206", "ULD_271", "ULD_003",
                "EX1_007", "BOT_700", "CFM_621", "GVG_096", "BOT_548", "ULD_208", "GVG_110", "ULD_178", "ULD_177", "ULD_193" };
            int riddles = 0, answered = 0, ended = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                var g = Riddled(new string[0], mana: 1, bossDeck: deck, seed: seed);
                for (int actions = 0; g.State == State.RUNNING && g.Turn <= 60 && actions < 2000; actions++)
                {
                    var off = g.CurrentPlayer.Opponent;
                    if (off.Choice != null && off.Choice.ChoiceType != ChoiceType.MULLIGAN)
                    {
                        if (off.Choice.SourceId == g.Player2.Hero.HeroPower.Id) riddles++;
                        var pick = (ChooseTask)LocalBot.Choose(off.Choice.Choices.Select(id => (PlayerTask)ChooseTask.Pick(off, id)).ToList());
                        var decision = g.GetPendingDecisions().Single(d => d.ControllerId == off.Id);
                        Check(g.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(decision.Id, decision.ControllerId, pick.Choices.ToArray()), out var why), "seed " + seed + ": off-turn answer refused: " + why);
                        answered++;
                        continue;
                    }
                    var task = LocalBot.Choose(g.CurrentPlayer.Options());
                    Check(g.Process(task), "seed " + seed + " turn " + g.Turn + ": task refused " + task);
                }
                if (g.State == State.COMPLETE) ended++;
            }
            Check(riddles > 0 && answered >= riddles, "riddles " + riddles + ", answered " + answered);
            Console.WriteLine("  TJ5: 12 games, " + ended + " ended, " + riddles + " riddles answered off turn");
        });
        if (Failures.Count != 0)
            throw new Exception($"Tombs Jythiros: {Failures.Count} failing case(s)\n  " + string.Join("\n  ", Failures));
        Console.WriteLine("PASS Tombs Jythiros: Riddle of the Sphinx asks the run player off turn and counters a guessed card of every type");
    }
}
