using System;
using System.Collections.Generic;
using System.Linq;

// The Wild ruleset's admission rows (combined Wild run design D1, chunk C5 "every card really draftable"). The combined universe
// holds cards no legacy run can reach: cards the old detector phrases make subjects ("Secret", "in your deck", "start of game",
// "questline") with no row of the main table, which therefore classified them as "unclassified" (or as a family default or a
// boss-only row) and refused them for the run player. These rows decide them for a Wild-ruleset run only: DungeonRunAdmission.Classify
// reads them first when asked with wild = true (the Wild run's PoolCardFailures with its universe, its deck changes, its Combined
// generation lists, the Wild catalog generator), and never otherwise, so every legacy verdict, list and ledger row stays as it was.
//
// Scopes. A Wild row admits the run player (Player) and, where the boss's AI can also play the card when its own generation
// yields it, the Generated scope (Any): the Wild match's generation lists (GeneratedRejects with combined) follow. Boss decks are
// fixed data checked by the main table; a Wild row never admits a boss deck card on its own (the mirror deck reads the main table).
//
// Evidence. Each family names the engine rule that carries the card, why the boss's fair search stays fair against it, and its
// proof in real Wild run games through the run setup path with the fair AI on both sides (verify suite wild/c-wild-admit: A the
// table, G the games, S the Start of Game, Odd/Even and Questline checks).
internal static partial class DungeonRunAdmission
{
    /// <summary>The lift of a Wild row's rejected boss scopes: boss decks are fixed data, checked by the main table.</summary>
    internal const string WildBossLift = "none: a Wild run card for the run player; boss decks are fixed data the main table checks";
    /// <summary>The lift of a Wild row that refuses a card for good: what the run layer or the fair AI would need first.</summary>
    internal const string WildRefusedLift = "none: refused in Wild runs (the reason names what the run layer or the fair AI lacks)";

    /// <summary>The Wild ruleset's rows: read by <see cref="Classify"/> with wild = true only, before the main table.</summary>
    internal static IReadOnlyList<AdmissionRule> WildRules => WildTable.Value.Rules;

    /// <summary>The Wild row of a card id, or null.</summary>
    internal static AdmissionRule WildRuleFor(string id) => id != null && WildTable.Value.ById.TryGetValue(id, out var rule) ? rule : null;

    private static readonly Lazy<(AdmissionRule[] Rules, Dictionary<string, AdmissionRule> ById)> WildTable =
        new Lazy<(AdmissionRule[] Rules, Dictionary<string, AdmissionRule> ById)>(() =>
        {
            var rules = BuildWildRules();
            var byId = new Dictionary<string, AdmissionRule>(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                if (rule.Ids == null || rule.Ids.Length == 0) throw new InvalidOperationException("DungeonRunAdmission: the Wild " + rule.Family + " row lists no card");
                if (rule.CatalogAdmit != null || rule.Requires != null)
                    throw new InvalidOperationException("DungeonRunAdmission: the Wild " + rule.Family + " row carries a catalog lift or a requirement");
                foreach (string id in rule.Ids)
                {
                    if (byId.ContainsKey(id)) throw new InvalidOperationException("DungeonRunAdmission: " + id + " has two Wild rows");
                    byId[id] = rule;
                }
            }
            return (rules, byId);
        });

    /// <summary>
    /// The "secret" mechanic of a Wild-ruleset run (<see cref="MechanicHolds"/>): the run player may hold Secrets and one of the
    /// run's own sources offers one the Wild verdict admits: the run row's Wild starters, the Wild catalog's entries that require no
    /// mechanic (so the check never reads the entries it gates), or the Secrets its Combined generation yields in a run class
    /// (<see cref="GeneratedSecretPool"/> with combined). A Wild run's boss keeps the open Secret pool (DungeonRunBossPilot), so no
    /// closed prior has to cover them.
    /// </summary>
    internal static bool WildSecretsHold(DungeonRunData data, IReadOnlyList<string> runClasses)
    {
        if (!PlayerSecretsAdmitted()) return false;
        bool Admitted(string id)
        {
            SabberStoneCore.Model.Card card;
            try { card = id == null ? null : SabberStoneCore.Model.Cards.FromId(id); } catch { card = null; }
            return card != null && card.IsSecret && Classify(card, id, AdmitScope.Player, null, catalogRun: true, wild: true).Admitted;
        }
        var rows = data.Classes.Where(c => c.ClassSet.SequenceEqual(runClasses)).ToList();
        var starters = new HashSet<string>(rows.SelectMany(r => r.WildDecks), StringComparer.Ordinal);
        if (data.Decks.Where(d => d.Wild && starters.Contains(d.Id)).SelectMany(d => d.Cards).Any(Admitted)) return true;
        var entries = (data.WildBundles ?? data.Bundles).Where(b => b.RequiresMechanic == null && b.EligibleFor(runClasses, null));
        if (entries.SelectMany(b => b.IsPool ? b.Candidates.Select(c => c.Id) : b.Cards).Any(Admitted)) return true;
        return GeneratedSecretPool(runClasses, combined: true).Count > 0;
    }

    private static AdmissionRule[] BuildWildRules() => new[]
    {
        // ---------------------------------------------------------------- Secrets and Secret cards
        new AdmissionRule
        {
            Family = "wild-secret-card", Admit = AdmitScope.Player, Lift = WildBossLift,
            Reason = "a Secret of a set past the five adventures. The run player's hidden Secret is a world of the boss's fair search: a Wild "
                + "run's boss keeps the open class pool (DungeonRunBossPilot: no closed prior in a Wild run; FairBotState.PlausibleOpponentSecretWorlds "
                + "widens to every implemented Secret once the history shows generation, a transfer or more Secrets than the pool holds), so "
                + "the boss never reads the Secret, and a Secret outside its pool costs the boss only. The engine resolves the trigger as a "
                + "public event. The boss side's generation of Secrets stays off (GameConfig.Player2ExcludeGeneratedSecrets), so its "
                + "generation never yields one (c-wild-admit A, G)",
            Ids = new[] { "BT_003", "BT_203", "BT_707", "BT_709", "BT_042", "SCH_706", "DMF_513", "DMF_236", "DMF_107", "DMF_123", "YOP_017",
                "WC_033", "BAR_550", "BAR_812", "AV_226", "TSC_929", "REV_825", "REV_827", "REV_828", "REV_516", "MAW_006", "MAW_010", "NX2_013",
                "JAM_003", "WW_422", "TTN_504", "DEEP_000", "CS3_016", "MIS_105", "END_024", "TIME_620", "JAIL_315" },
        },
        new AdmissionRule
        {
            Family = "wild-secret-from-deck", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "reads, discounts, draws or casts Secrets of its owner's own cards, or counts its owner's Secrets that triggered "
                + "(history facts), or holds every Secret in place (Tight-Lipped Witness, a public aura): it generates no Secret, so for "
                + "either side the owner knows what it plays, and the opponent's Secret worlds follow the public Secret zone, as the main "
                + "table's secret-from-deck rows (c-wild-admit A, G)",
            Ids = new[] { "KAR_037", "ICC_086", "BT_711", "DMF_102", "DMF_106", "DMF_109", "DMF_079", "DMF_086", "YOP_016", "BAR_875", "BAR_876",
                "BAR_879", "BAR_890", "AV_224", "AV_335", "AV_147", "REV_900", "REV_826", "REV_513", "REV_841", "REV_829", "MAW_101", "MAW_032",
                "JAM_001", "TTN_088" },
        },
        new AdmissionRule
        {
            Family = "wild-secret-generated", Admit = AdmitScope.Player, Lift = BossGeneratedSecretsLift,
            Reason = "generates, Discovers, recasts or casts Secrets (or copies the opponent's into play). A Wild run is a catalog run: the "
                + "run player's generation of Secrets is on (GameConfig.Player1ExcludeGeneratedSecrets off), and the boss's open Secret "
                + "pool widens to every implemented Secret once the history shows the generation (FairBotState; Faceless Enigma, which "
                + "also casts one for the boss, is named there). The boss side's generated Secrets stay off, so the boss's own "
                + "generation never yields one of these cards (c-wild-admit A, G)",
            Ids = new[] { "BT_022", "BT_188", "DMF_105", "DMF_122", "DMF_088", "BAR_030", "BAR_430", "SW_049", "AV_113", "REV_945", "REV_515",
                "MAW_018", "ETC_028", "TTN_302", "TOY_037", "WON_040", "TOY_520", "JAIL_321", "WW_432", "MIS_914", "TIME_860" },
        },
        new AdmissionRule
        {
            Family = "wild-secret-destroy", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "destroys enemy Secrets: they leave the Secret zone by a public event (a buff counts them, a public number), and the "
                + "loser's own Secrets were known to it while the opponent's worlds follow the zone, as after any triggered Secret; it "
                + "generates no Secret (Eater of Secrets keeps its boss row in a legacy run) (c-wild-admit A, G)",
            Ids = new[] { "EX1_186", "GIL_648", "OG_254" },
        },

        // ---------------------------------------------------------------- deck-dependent: conditions, copies, origins
        new AdmissionRule
        {
            Family = "wild-deck-condition", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "a condition on its owner's own deck as the engine holds it in the match (no minions, no spells, no Neutral cards, only "
                + "odd- or even-Cost cards, no cards of one Cost, a card count, empty, one minion type, the Cost of every minion), "
                + "evaluated on the run deck as dealt, so right for any run deck size; the owner knows its own deck list and the engine "
                + "evaluates the condition, as the main table's highlander rows (c-wild-admit A, G)",
            Ids = new[] { "LOOT_217", "GIL_130", "GIL_530", "GIL_837", "GIL_838", "ICC_852", "ICC_853", "BT_021", "BT_291", "DAL_554", "DMF_241",
                "BAR_079", "BAR_916", "BAR_919", "REV_951", "MAW_017", "NX2_023", "RLK_208", "RLK_211", "TOY_371", "TOY_372", "TOY_374", "MIS_107",
                "TIME_443", "TIME_446", "TIME_448", "TIME_449", "END_035", "JAIL_307", "JAIL_311", "JAIL_456", "JAM_030", "TLC_110", "AV_100",
                "JAIL_035", "JAIL_328" },
        },
        new AdmissionRule
        {
            Family = "wild-started-with", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "a condition on the deck its owner started with (no duplicates, no spells, a rune card, ten different Costs, the "
                + "starting minions' total Cost), read from the history's frozen starting decks (HistoryFacts.FreezeInitial, before the "
                + "opening deal: the run deck as staged by the run setup) or the live deck: the owner knows its own deck list and the "
                + "engine evaluates it (c-wild-admit A, G)",
            Ids = new[] { "WW_401", "WW_010", "WW_337", "WW_815", "WW_824", "WW_392", "WW_0700", "DEEP_037", "DEEP_020", "WON_066", "JAIL_806",
                "CATA_213", "TOY_823", "TLC_100" },
        },
        new AdmissionRule
        {
            Family = "wild-from-own-deck", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "copies, Discovers, summons, reveals, counts or draws cards of its owner's own deck: the owner's deck is a known "
                + "multiset with a sampled order (the boss's own-deck ledger), the opponent sees a hand count or a public summon, as the "
                + "main table's from-own-deck rows (c-wild-admit A, G)",
            Ids = new[] { "DMF_516", "DMF_053", "DMF_055", "DED_002", "AV_116", "AV_267", "REV_901", "REV_015", "RLK_217", "TTN_430", "WON_028",
                "TOY_351", "TOY_884", "LEG_CS3_015", "JAIL_734", "JAIL_379", "SCH_703" },
        },
        new AdmissionRule
        {
            Family = "wild-not-started-in-deck", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "reads which cards started in its owner's deck (SelfCondition.IsNotStartInDeck over the history's frozen starting "
                + "decks: the run deck as staged), right for any run deck size, as the main table's not-started-in-deck rows "
                + "(c-wild-admit A, G)",
            Ids = new[] { "DMF_518", "BAR_545", "SW_065", "RLK_803", "TTN_712", "TTN_481", "WW_430", "VAC_447", "GDB_121", "GDB_128", "EDR_251",
                "EDR_256", "TLC_364", "DINO_409", "JAIL_380" },
        },
        new AdmissionRule
        {
            Family = "wild-deck-wide-change", Admit = AdmitScope.Player, Lift = BossDeckLedgerLift,
            Reason = "rewrites, buffs, discounts, reorders, transforms or adds to the cards of its owner's deck (Cost, stats, type, order, "
                + "copies shuffled in): the engine applies it, and the boss's search reads the result as engine state of the run player's "
                + "cards when they are drawn; the boss's own-deck ledger does not carry such a rewrite, so its generation never yields "
                + "one, as the main table's deck-wide-change rows (c-wild-admit A, G)",
            Ids = new[] { "BT_002", "BT_323", "DMF_108", "DMF_534", "SW_078", "TID_710", "ICC_851", "RLK_216", "RLK_593", "ETC_417", "TOY_805",
                "GDB_304", "GDB_467", "EDR_230", "EDR_873", "TSC_940", "SCH_607", "MAW_031", "AV_223", "JAIL_882", "BAR_721" },
        },
        new AdmissionRule
        {
            Family = "wild-deck-removal", Admit = AdmitScope.Player, Lift = BossDeckLedgerLift,
            Reason = "destroys, eats or shreds cards of its owner's deck (a Soul Fragment, a minion, cards for each kill): the engine "
                + "removes them; the boss's own-deck ledger does not remove an eaten card, so its generation never yields one, as the "
                + "main table's Gral row (TRL_409) (c-wild-admit A, G)",
            Ids = new[] { "SCH_343", "SCH_517", "SCH_704", "SCH_355", "BAR_911", "RLK_120", "EDR_494" },
        },

        // ---------------------------------------------------------------- Start of Game and Questlines
        new AdmissionRule
        {
            Family = "wild-start-of-game", Admit = AdmitScope.Any, Lift = NoneCollectible,
            Reason = "a Start of Game effect of a run deck card, resolved by the engine for the run deck as the run setup stages it: a "
                + "GAME_START deck trigger before the opening deal (Baku the Mooneater, Genn Greymane and Prince Malchezaar read the "
                + "deck as staged: DeckZone parity is kept from every card added) or StartOfGameRules after both mulligans and before the "
                + "first decision; every result is a public hero, hero power, Mana, deck-count or board change the boss's search sees. "
                + "Nozdormu the Eternal needs both players' decks to hold it and no boss deck does. A generated copy is never in a "
                + "starting deck, so it is the plain card (c-wild-admit S, G)",
            Ids = new[] { "KAR_096", "GIL_692", "GIL_826", "DMF_254", "SW_448", "RLK_214", "GDB_234", "EDR_845", "CATA_EVENT_110", "JAIL_509",
                "JAIL_800", "EDR_000", "JAIL_384", "JAIL_860", "CS3_035" },
        },
        new AdmissionRule
        {
            Family = "wild-questline", Admit = AdmitScope.Player, Lift = WildBossLift,
            Reason = "a Questline (QuestlineRules: one quest slot of three stages, each completing once and putting the next into play): "
                + "the engine deals it into its owner's opening hand like a Quest (Game.BeginDraw: a Questline is a Quest of the modern "
                + "quest zone, never a Sidequest), from a run deck as from any deck; its progress and rewards are public quest-zone "
                + "events the boss's search sees; random generation never yields a Questline (Card.IsUngeneratedQuest) (c-wild-admit S, G)",
            Ids = new[] { "SW_028", "SW_428", "SW_313", "SW_031", "SW_433", "SW_039", "SW_450", "SW_322", "SW_052", "SW_091" },
        },

        // ---------------------------------------------------------------- refused in Wild runs, with the reason
        new AdmissionRule
        {
            Family = "wild-hidden-choice", Admit = AdmitScope.None, Lift = WildRefusedLift,
            Reason = "a secret choice the opponent may not see (Okani's Counter target, which copy secretly dies, Rhythm and Roots' secret "
                + "option, the card Ancient Augur secretly marks) or a choice among the opponent's hidden hand cards (Ghastly Gravedigger): "
                + "the choice lives on a public entity's enchantment or reads the boss's hand, and the boss's fair view redacts neither, so "
                + "its search would read the secret",
            Ids = new[] { "TSC_032", "SCH_351", "EDR_780", "ETC_387", "JAIL_303", "REV_959" },
        },
        new AdmissionRule
        {
            Family = "wild-run-rule-conflict", Admit = AdmitScope.None, Lift = WildRefusedLift,
            Reason = "a match-wide rule of its own that the run layer already owns: Cho'gall corrupts the match with a random anomaly on top "
                + "of the run's own global rules (DungeonRunGlobalRules), and Broxigar is a Fabled card whose Demons from Argus join only "
                + "through deckbuilding (FabledRules), never a run deck's one-card adds",
            Ids = new[] { "YOG_530", "TIME_020" },
        },
        new AdmissionRule
        {
            Family = "wild-deck-size", Admit = AdmitScope.None, Lift = WildRefusedLift,
            Reason = "sets the deck's size or replaces the deck (a 40-card deck and 40 Health, an Experimental Deck, ten Rafaams, 20 cards "
                + "copied from the enemy): a run deck has no size rule and its Health is the run's (DungeonRunDeck, the act knobs)",
            Ids = new[] { "REV_018", "TOY_700", "TIME_005", "JAIL_430" },
        },
        new AdmissionRule
        {
            Family = "wild-deckbuilding", Admit = AdmitScope.None, Lift = WildRefusedLift,
            Reason = "needs a deckbuilding pick or sideboard (E.T.C.'s band, Zilliax Deluxe's modules, King of the Underbelly's "
                + "contraband, Beatrix's ten copies): a run deck is built one draft at a time and has no sideboard",
            Ids = new[] { "ETC_080", "TOY_330", "JAIL_831", "JAIL_397" },
        },
    };
}
