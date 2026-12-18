using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B8 (CardSets/Standard/Wave2NathriaCardsGen.cs, Wave2FestivalCardsGen.cs, Wave2TitansCardsGen.cs): Murder at
// Castle Nathria, Festival of Legends and TITANS with their mini-sets, and the hidden Core copies of the Nathria cards. Each card is
// played in a match and its effect checked: damage and its targets (with Spell Damage where the card is a spell and its row says so,
// and without it where it does not), random targets across seeds, stats and keywords, summons by id, copies, draws and discards,
// costs in hand (adaptive, auras on either hand, a cost in Health, one-turn and lasting discounts), Combo, Choose One, Discover and
// its pool, random generation, a choice of a card in hand, a swap in hand, Magnetic, Overload, a timed Aura spell, deathrattles
// (given by an enchantment too), triggers on the right side, and for a card with a trigger, an aura, a lasting enchantment or a
// pending choice a clone and snapshot round trip. A copy that is a reprint row (Reprints.ApplyAdded) plays its original's case under
// its own id (and CardsWave2Proof.Reprints plays it against the original).
internal static class CardsWave2B8Proof
{
    private static readonly string[] Batch =
    {
        "CORE_MAW_020", "CORE_REV_251", "CORE_REV_307", "CORE_REV_313", "CORE_REV_319", "CORE_REV_338", "CORE_REV_510",
        "CORE_REV_511", "CORE_REV_517", "CORE_REV_837", "CORE_REV_838", "CORE_REV_845", "CORE_REV_930", "CORE_REV_952", "ETC_072",
        "ETC_081", "ETC_086", "ETC_105", "ETC_326", "ETC_328", "ETC_379", "ETC_410", "ETC_418", "JAM_002", "JAM_005", "JAM_006",
        "JAM_013", "JAM_021", "JAM_027", "JAM_028", "JAM_034", "MAW_020", "MAW_028", "REV_251", "REV_307", "REV_313", "REV_319",
        "REV_338", "REV_510", "REV_511", "REV_517", "REV_837", "REV_838", "REV_845", "REV_930", "REV_952", "TTN_080", "TTN_456",
        "TTN_466", "TTN_467", "TTN_700", "TTN_754", "TTN_832", "TTN_835", "TTN_854", "YOG_403",
    };

    [GroupProof("cards-wave2-b8")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B8 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("ETC_081", "KAR_712"), ("ETC_328", "ICC_812"), ("ETC_418", "LOOT_033"), ("REV_838", "OG_028"),
            ("TTN_466", "CFM_756") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B8", Batch, new (string, Action)[]
        {
            ("MAW_020", () => Stenographer("MAW_020")), ("CORE_MAW_020", () => Copy("CORE_MAW_020", "MAW_020", Stenographer)),
            ("REV_251", () => Sinrunner("REV_251")), ("CORE_REV_251", () => Copy("CORE_REV_251", "REV_251", Sinrunner)),
            ("REV_307", () => NaturalCauses("REV_307")), ("CORE_REV_307", () => Copy("CORE_REV_307", "REV_307", NaturalCauses)),
            ("REV_313", () => PlantedEvidence("REV_313")), ("CORE_REV_313", () => Copy("CORE_REV_313", "REV_313", PlantedEvidence)),
            ("REV_319", () => Sesselie("REV_319")), ("CORE_REV_319", () => Copy("CORE_REV_319", "REV_319", Sesselie)),
            ("REV_338", () => DredgerStaff("REV_338")), ("CORE_REV_338", () => Copy("CORE_REV_338", "REV_338", DredgerStaff)),
            ("REV_510", () => Kryxis("REV_510")), ("CORE_REV_510", () => Copy("CORE_REV_510", "REV_510", Kryxis)),
            ("REV_511", () => Bibliomite("REV_511")), ("CORE_REV_511", () => Copy("CORE_REV_511", "REV_511", Bibliomite)),
            ("REV_517", () => CriminalLineup("REV_517")), ("CORE_REV_517", () => Copy("CORE_REV_517", "REV_517", CriminalLineup)),
            ("REV_837", () => MuckPlumber("REV_837")), ("CORE_REV_837", () => Copy("CORE_REV_837", "REV_837", MuckPlumber)),
            ("REV_838", () => Gigantotem("REV_838")), ("CORE_REV_838", () => Copy("CORE_REV_838", "REV_838", Gigantotem)),
            ("REV_845", () => VolatileSkeleton("REV_845")), ("CORE_REV_845", () => Copy("CORE_REV_845", "REV_845", VolatileSkeleton)),
            ("REV_930", () => CrazedWretch("REV_930")), ("CORE_REV_930", () => Copy("CORE_REV_930", "REV_930", CrazedWretch)),
            ("REV_952", () => SinfulSousChef("REV_952")), ("CORE_REV_952", () => Copy("CORE_REV_952", "REV_952", SinfulSousChef)),
            ("MAW_028", MawswornBailiff),
            ("ETC_072", Beatboxer), ("ETC_081", VoidVirtuoso), ("ETC_086", AmplifiedElekk), ("ETC_105", StereoTotem), ("ETC_326", Paparazzi),
            ("ETC_328", LeadDancer), ("ETC_379", HarmonicMood), ("ETC_410", Snakebite), ("ETC_418", InstrumentTech), ("JAM_002", StarPower),
            ("JAM_005", YellingYodeler), ("JAM_006", ColdFeet), ("JAM_013", JamSession), ("JAM_021", OneHitWonder), ("JAM_027", Fanboy),
            ("JAM_028", BloodTreant), ("JAM_034", SpeakerStomper),
            ("TTN_080", FableStablehand), ("TTN_456", ThornveilTentacle), ("TTN_466", Minotauren), ("TTN_467", CraftsmansHammer),
            ("TTN_700", ContainmentUnit), ("TTN_754", RavenousKraken), ("TTN_832", TroggExile), ("TTN_835", Thorim),
            ("TTN_854", InventorsAura), ("YOG_403", Aerosoilizer),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword, cost 4
    private const string Golem = "CS2_186"; // 7/7, cost 7
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast, cost 2
    private const string AzureDrake = "EX1_284"; // 4/5 (37.0 rebalance; was 4/4) Dragon, Spell Damage +1, cost 5
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // 6 damage, a Mage spell, cost 4
    private const string Moonfire = "CS2_008"; // 1 damage, cost 0
    private const string Innervate = "EX1_169"; // a spell with no target, cost 0
    private const string CircleOfHealing = "EX1_621"; // restore 4 Health to all minions, cost 0
    private const string LeperGnome = "EX1_029"; // Deathrattle: 2 damage to the enemy hero
    private const string AnnoyOTron = "GVG_085"; // 1/2 Mech with Taunt and Divine Shield, cost 2
    private const string FlametongueTotem = "EX1_565"; // 0/3 Totem, cost 2
    private const string LightningBolt = "EX1_238"; // 3 damage, Overload (1), cost 1

    private static void Check(bool condition, string message) => Wave2Play.Check(condition, message);

    private static void Stats(string id, int cost, int atk = -1, int health = -1)
    {
        var card = Cards.FromId(id);
        Check(card.Cost == cost && (atk < 0 || card.ATK == atk) && (health < 0 || card.Health == health),
            id + " is " + cost + (atk < 0 ? "" : " " + atk + "/" + health) + " (its own row)");
    }

    private static bool Has(IEntity entity, string enchantment) =>
        (entity as IPlayable)?.AppliedEnchantments?.Any(e => e.Card.Id == enchantment) == true;

    private static bool Dead(Controller player, Minion minion) => !player.BoardZone.Contains(minion);

    private static bool CanPlay(Controller player, IPlayable source) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id);

    private static bool CanAttack(Controller player, Minion minion, ICharacter target) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == minion.Id && t.Target?.Id == target.Id);

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target?.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

    private static void Pick(Game game, Controller player, int choice) => Check(game.Process(ChooseTask.Pick(player, choice)), "pick accepted");

    private static Card[] Offered(Game game, Controller player) =>
        player.Choice?.Choices.Select(id => game.IdEntityDic[id].Card).ToArray() ?? Array.Empty<Card>();

    private static int Taken(IEnumerable<ICharacter> characters) => characters.Sum(c => c.Damage);

    private static void Hand(Controller player, params string[] ids) { foreach (string id in ids) Core2026Proof.Add(player, id); }

    // A match whose player 1 deck is this filler with these cards in the middle (not in the opening hand), in this order.
    private static Game WithDeck(CardClass cls, string filler, params string[] middle)
    {
        var deck = Enumerable.Repeat(Cards.FromId(filler), 30).ToList();
        for (int i = 0; i < middle.Length; i++) deck[12 + i] = Cards.FromId(middle[i]);
        var game = new Game(new GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true,
            Logging = false, FormatType = FormatType.FT_WILD, Player1HeroClass = cls, Player2HeroClass = CardClass.MAGE,
            Player1Deck = deck, Player2Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList() });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }

    // A copy that is a reprint row: its original's whole behaviour and numbers, and the original's case played as it.
    private static void Copy(string id, string originalId, Action<string> play)
    {
        Card card = Cards.FromId(id), original = Cards.FromId(originalId);
        Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId
            && ReferenceEquals(card.Power, original.Power) && card.Identity == original.Identity && card.Name == original.Name
            && card.Cost == original.Cost && card.ATK == original.ATK && card.Health == original.Health && card.Type == original.Type
            && card.Class == original.Class && card[GameTag.OVERLOAD] == original[GameTag.OVERLOAD]
            && card.PlayRequirements.OrderBy(p => p.Key).SequenceEqual(original.PlayRequirements.OrderBy(p => p.Key)),
            id + " reprints " + originalId + " (same card, same numbers, same targeting)");
        play(id);
    }

    // A random card a task made: never a wave card (they are in no pool).
    private static bool Pooled(Card card) => card != null && !AddedCards.Contains(card.Id) && !AddedCards.Wave2Support.Contains(card.Id);

    // ------------------------------------------------------------------------------------------------ Murder at Castle Nathria

    private static void Stenographer(string id)
    {
        Stats(id, 6, 4, 4);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var held = Core2026Proof.Add(me, id);
        Check(held.Cost == 6, "no card played: 6");
        Play(g, me, Wisp); Play(g, me, Wisp);
        Check(held.Cost == 4, "two cards played this turn: (2) less");
        RoundTrip(g, "Scribbling Stenographer", game =>
        {
            End(game);
            Play(game, game.Player2, Wisp);
            Check(At<IPlayable>(game, held).Cost == 6, "a new turn, and the opponent's cards do not count");
        });
        var r = New(CardClass.ROGUE); var p = r.Player1; var theirs = Summon(r.Player2, Yeti);
        var rush = (Minion)Play(r, p, id);
        Check(rush.IsRush && CanAttack(p, rush, theirs) && !CanAttack(p, rush, r.Player2.Hero), "Rush: a minion, not the hero, this turn");
    }

    private static void Sinrunner(string id)
    {
        Stats(id, 5, 6, 5);
        var hit = new HashSet<string>();
        for (int seed = 1; seed <= 10; seed++)
        {
            var g = New(CardClass.PRIEST, seed); var me = g.Player1; var op = g.Player2;
            var runner = (Minion)Play(g, me, id);
            var mine = Summon(me, Golem); var a = Summon(op, Yeti); var b = Summon(op, Crocolisk);
            Check(runner.Card.IsRace(Race.BEAST) && runner.HasDeathrattle, "a Beast with a Deathrattle");
            Core2026Proof.Kill(g, runner);
            Check(op.BoardZone.Count == 1 && me.BoardZone.Single() == mine && op.Hero.Damage == 0, "Deathrattle: one random enemy minion destroyed, not yours");
            hit.Add(Dead(op, a) ? "a" : "b");
        }
        Check(hit.Count == 2, "random over seeds");
        var none = New(CardClass.PRIEST); var p = none.Player1; var mine2 = Summon(p, Yeti);
        Core2026Proof.Kill(none, (Minion)Play(none, p, id));
        Check(p.BoardZone.Single() == mine2, "no enemy minion: nothing");
    }

    private static void NaturalCauses(string id)
    {
        Stats(id, 2);
        Stats("REV_336t2", 1, 2, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, id);
        Check(CanTarget(me, spell, golem) && CanTarget(me, spell, op.Hero) && CanTarget(me, spell, me.Hero), "any character");
        PlayHeld(g, me, spell, golem);
        Check(golem.Damage == 2 && me.BoardZone.Single().Card.Id == "REV_336t2" && op.BoardZone.Count == 1, "2 damage; a 2/2 Treant for you");
        Summon(me, AzureDrake);
        Play(g, me, id, op.Hero);
        Check(op.Hero.Damage == 3 && me.BoardZone.Count(m => m.Card.Id == "REV_336t2") == 2, "Spell Damage +1: 3");
    }

    private static void PlantedEvidence(string id)
    {
        Stats(id, 1);
        var g = New(CardClass.DRUID); var me = g.Player1;
        Play(g, me, id);
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL && (c.Class == CardClass.DRUID || c.Class == CardClass.NEUTRAL) && Pooled(c))
            && offered.Select(c => c.Id).Distinct().Count() == 3, "Discover: three different Druid spells, never a wave card");
        var choice = me.Choice.Choices[0];
        RoundTrip(g, "Planted Evidence (choice pending)", game => Pick(game, game.Player1, choice));
        var picked = me.HandZone.Single();
        int printed = picked.Card.Cost;
        Check(picked.Id == choice && Has(picked, "REV_313e") && picked.Cost == Math.Max(0, printed - 2), "the pick in your hand, (2) less this turn");
        RoundTrip(g, "Planted Evidence (discount)", game =>
        {
            End(game);
            Check(At<IPlayable>(game, picked).Cost == printed, "this turn only");
            End(game);
            Check(At<IPlayable>(game, picked).Cost == printed, "still the printed cost on your next turn");
        });
        var classes = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var s = New(CardClass.DRUID, seed); Play(s, s.Player1, id);
            foreach (var c in Offered(s, s.Player1)) classes.Add(c.Id);
        }
        Check(classes.Count > 3, "random over seeds");
    }

    private static void Sesselie(string id)
    {
        Stats(id, 8, 8, 8);
        var g = WithDeck(CardClass.DRUID, Fireball, Golem);
        var me = g.Player1;
        var fae = (Minion)Play(g, me, id);
        Check(fae.HasTaunt && fae.HasDeathrattle, "Taunt and a Deathrattle");
        Core2026Proof.Kill(g, fae);
        var drawn = me.HandZone.Single();
        Check(drawn.Card.Id == Golem && drawn.Cost == 0 && Has(drawn, "REV_319e") && me.DeckZone.All(c => c.Card.Id == Fireball)
            && g.Player2.HandZone.Count == 0, "Deathrattle: draw the deck's minion, not a spell; (8) less (7 to 0)");
        RoundTrip(g, "Sesselie", game =>
        {
            End(game); End(game);
            Check(At<IPlayable>(game, drawn).Cost == 0, "lasting, not this turn only");
        });
        var big = WithDeck(CardClass.DRUID, Fireball, "EX1_620"); // Molten Giant, cost 20 (less per damage taken)
        Core2026Proof.Kill(big, (Minion)Play(big, big.Player1, id));
        var giant = big.Player1.HandZone.Single();
        Check(giant.Cost == giant.Card.Cost - 8, "a 20-Cost minion costs 12");
        var spells = WithDeck(CardClass.DRUID, Fireball);
        Core2026Proof.Kill(spells, (Minion)Play(spells, spells.Player1, id));
        Check(spells.Player1.HandZone.Count == 0, "no minion in the deck: no draw");
    }

    private static void DredgerStaff(string id)
    {
        Stats(id, 1, 1, 2);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var yeti = Core2026Proof.Add(me, Yeti); var wisp = Core2026Proof.Add(me, Wisp); var ball = Core2026Proof.Add(me, Fireball);
        var theirs = Core2026Proof.Add(op, Yeti);
        Play(g, me, id);
        Check(((Minion)yeti).Health == 6 && ((Minion)wisp).Health == 2 && ((Minion)yeti).AttackDamage == 4 && !Has(ball, "REV_338e")
            && ((Minion)theirs).Health == 5 && me.BoardZone.Single().Health == 2, "Battlecry: minions in your hand +1 Health (not spells, not the opponent's)");
        RoundTrip(g, "Dredger Staff", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, yeti).Health == 6, "lasting");
        });
    }

    private static void Kryxis(string id)
    {
        Stats(id, 4, 7, 7);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        Hand(me, Yeti, Fireball, Wisp); var theirs = Core2026Proof.Add(op, Yeti);
        int deck = me.DeckZone.Count;
        var kryxis = (Minion)Play(g, me, id);
        Check(me.HandZone.Count == 0 && me.GraveyardZone.Count(c => c.Card.Id == Yeti || c.Card.Id == Fireball || c.Card.Id == Wisp) == 3
            && op.HandZone.Single() == theirs && me.DeckZone.Count == deck, "Battlecry: discard your hand (three cards), not the opponent's");
        Core2026Proof.Kill(g, kryxis);
        Check(me.HandZone.Count == 3 && me.DeckZone.Count == deck - 3 && op.HandZone.Count == 1, "Deathrattle: draw 3 cards");
    }

    private static void Bibliomite(string id)
    {
        Stats(id, 2, 5, 4);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var ball = Core2026Proof.Add(me, Fireball); var yeti = Core2026Proof.Add(me, Yeti); var theirs = Core2026Proof.Add(op, Wisp);
        int deck = me.DeckZone.Count;
        Play(g, me, id);
        Check(me.Choice != null && me.Choice.Choices.OrderBy(x => x).SequenceEqual(new[] { ball.Id, yeti.Id }.OrderBy(x => x)),
            "Battlecry: choose a card in your hand (not the opponent's)");
        RoundTrip(g, "Bibliomite (choice pending)", game => PlayerDecisionProof.Answer(game, ball.Id));
        Check(me.Choice == null && me.HandZone.Single() == yeti && ball.Zone == me.DeckZone && me.DeckZone.Count == deck + 1
            && op.HandZone.Single() == theirs, "the chosen card shuffled into your deck; no draw");
        var empty = New(CardClass.DEMONHUNTER); var p = empty.Player1; int d = p.DeckZone.Count;
        var mite = (Minion)Play(empty, p, id);
        Check(p.Choice == null && p.BoardZone.Single() == mite && p.DeckZone.Count == d, "an empty hand: nothing to choose");
    }

    private static void CriminalLineup(string id)
    {
        Stats(id, 8);
        Check(Cards.FromId(id)[GameTag.OVERLOAD] == 2, "Overload (2)");
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, id);
        Check(CanTarget(me, spell, yeti) && !CanTarget(me, spell, theirs) && !CanTarget(me, spell, me.Hero), "a friendly minion only");
        PlayHeld(g, me, spell, yeti);
        Check(me.BoardZone.Count == 4 && me.BoardZone.All(m => m.Card.Id == Yeti) && op.BoardZone.Count == 1 && me.OverloadOwed == 2,
            "three copies of it for you; Overload (2)");
        var five = New(CardClass.SHAMAN); var p = five.Player1;
        var wisp = Summon(p, Wisp); for (int i = 0; i < 4; i++) Summon(p, Golem);
        Play(five, p, id, wisp);
        Check(p.BoardZone.Count == 7 && p.BoardZone.Count(m => m.Card.Id == Wisp) == 3, "two free slots: two copies");
    }

    private static void MuckPlumber(string id)
    {
        Stats(id, 5, 5, 5);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var mine = Core2026Proof.Add(me, Yeti); var ball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Yeti);
        var plumber = (Minion)Play(g, me, id);
        Check(mine.Cost == 6 && theirs.Cost == 6 && ball.Cost == 4, "minions in both hands cost (2) more; spells do not");
        RoundTrip(g, "Muck Plumber", game =>
        {
            End(game);
            Check(At<IPlayable>(game, theirs).Cost == 6, "on the opponent's turn too");
            Core2026Proof.Kill(game, At<Minion>(game, plumber));
            Check(At<IPlayable>(game, theirs).Cost == 4 && At<IPlayable>(game, mine).Cost == 4, "gone with it");
        });
    }

    private static void Gigantotem(string id)
    {
        Stats(id, 10, 8, 8);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var held = Core2026Proof.Add(me, id);
        Check(held.Card.IsRace(Race.TOTEM), "a Totem");
        Play(g, me, FlametongueTotem); Play(g, me, FlametongueTotem);
        Check(held.Cost == 8, "two Totems summoned: (2) less");
        RoundTrip(g, "Gigantotem", game =>
        {
            End(game);
            Play(game, game.Player2, FlametongueTotem);
            End(game);
            Check(At<IPlayable>(game, held).Cost == 8, "this game, not this turn; the opponent's Totems do not count");
        });
    }

    private static void VolatileSkeleton(string id)
    {
        Stats(id, 2, 2, 2);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var skeleton = (Minion)Play(g, me, id); var mine = Summon(me, Golem); var theirs = Summon(op, Golem);
            Check(skeleton.Card.IsRace(Race.UNDEAD) && skeleton.HasDeathrattle, "an Undead with a Deathrattle");
            Core2026Proof.Kill(g, skeleton);
            Check(Taken(new ICharacter[] { op.Hero, theirs }) == 2 && mine.Damage == 0 && me.Hero.Damage == 0, "Deathrattle: 2 damage to a random enemy");
            hero |= op.Hero.Damage == 2; minion |= theirs.Damage == 2;
        }
        Check(hero && minion, "the enemy hero or a minion, over seeds");
    }

    private static void CrazedWretch(string id)
    {
        Stats(id, 2, 1, 4);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var wretch = (Minion)Play(g, me, id);
        Check(wretch.AttackDamage == 1 && !wretch.HasCharge && !CanAttack(me, wretch, op.Hero), "undamaged: 1 Attack, no Charge");
        Play(g, me, Moonfire, wretch);
        Check(wretch.AttackDamage == 3 && wretch.HasCharge && CanAttack(me, wretch, op.Hero), "damaged: +2 Attack and Charge (it attacks this turn)");
        RoundTrip(g, "Crazed Wretch", game =>
        {
            Play(game, game.Player1, CircleOfHealing);
            var w = At<Minion>(game, wretch);
            Check(w.AttackDamage == 1 && !w.HasCharge, "healed: neither");
        });
    }

    private static void SinfulSousChef(string id)
    {
        Stats(id, 1, 2, 1);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var chef = (Minion)Play(g, me, id);
        Check(chef.Card.IsRace(Race.UNDEAD), "an Undead");
        Core2026Proof.Kill(g, chef);
        Check(me.HandZone.Count == 2 && me.HandZone.All(c => c.Card.Id == "CS2_101t") && op.HandZone.Count == 0, "Deathrattle: two Silver Hand Recruits for you");
    }

    private static void MawswornBailiff()
    {
        Stats("MAW_028", 5, 4, 4);
        Stats("MAW_028e2", 0);
        var g = New(CardClass.WARRIOR); var me = g.Player1;
        me.Hero.Armor = 3;
        var held = Core2026Proof.Add(me, "MAW_028");
        Check(!PoweredUp.IsMet(held), "no glow with 3 Armor");
        PlayHeld(g, me, held);
        Check(((Minion)held).AttackDamage == 4 && ((Minion)held).Health == 4 && ((Minion)held).HasTaunt, "3 Armor: 4/4 Taunt");
        var up = New(CardClass.WARRIOR); var p = up.Player1;
        p.Hero.Armor = 4;
        var held2 = Core2026Proof.Add(p, "MAW_028");
        Check(PoweredUp.IsMet(held2), "glows with 4 Armor");
        PlayHeld(up, p, held2);
        Check(((Minion)held2).AttackDamage == 8 && ((Minion)held2).Health == 8 && Has(held2, "MAW_028e2") && p.Hero.Armor == 4,
            "4 Armor: +4/+4 (the Armor stays)");
        RoundTrip(up, "Mawsworn Bailiff", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, (Minion)held2).AttackDamage == 8, "lasting");
        });
        var theirs = New(CardClass.WARRIOR); theirs.Player2.Hero.Armor = 10;
        var held3 = (Minion)Play(theirs, theirs.Player1, "MAW_028");
        Check(held3.AttackDamage == 4, "the opponent's Armor does not count");
    }

    // ------------------------------------------------------------------------------------------------ Festival of Legends

    private static void Beatboxer()
    {
        Stats("ETC_072", 3, 4, 3);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var theirs = Summon(op, Golem); var mine = Summon(me, Golem);
        Play(g, me, "ETC_072");
        Check(Taken(new ICharacter[] { op.Hero, theirs }) == 0, "no Combo: nothing");
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.ROGUE, seed); var p = s.Player1; var o = s.Player2;
            var a = Summon(o, Golem); var b = Summon(o, Golem); var m = Summon(p, Golem);
            Play(s, p, Wisp);
            Play(s, p, "ETC_072");
            Check(Taken(new ICharacter[] { o.Hero, a, b }) == 4 && m.Damage == 0 && p.Hero.Damage == 0, "Combo: 4 damage split among the enemies");
            hero |= o.Hero.Damage > 0; minion |= a.Damage + b.Damage > 0;
        }
        Check(hero && minion, "the hero and minions, over seeds");
    }

    private static void VoidVirtuoso()
    {
        Stats("ETC_081", 1, 1, 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Play(g, me, "ETC_081");
        Play(g, me, Fireball, me.Hero);
        Check(me.Hero.Damage == 0 && me.Hero.IsImmune, "during your turn your hero is Immune");
        RoundTrip(g, "Void Virtuoso", game =>
        {
            End(game);
            Play(game, game.Player2, Fireball, game.Player1.Hero);
            Check(game.Player1.Hero.Damage == 6, "not during the opponent's turn");
        });
    }

    private static void AmplifiedElekk()
    {
        Stats("ETC_086", 10, 6, 12);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var elekk = (Minion)Play(g, me, "ETC_086");
        var a = Summon(op, Yeti); var b = Summon(op, Wisp); var mine = Summon(me, Yeti);
        Check(elekk.HasTaunt && elekk.Card.IsRace(Race.BEAST), "Taunt; a Beast");
        Core2026Proof.Kill(g, elekk);
        Check(a.Damage == 3 && Dead(op, b) && mine.Damage == 0 && op.Hero.Damage == 0 && me.Hero.Damage == 0,
            "Deathrattle: 3 damage to all enemy minions only");
    }

    private static void StereoTotem()
    {
        Stats("ETC_105", 2, 0, 3);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var totem = (Minion)Play(g, me, "ETC_105");
        Check(totem.Card.IsRace(Race.TOTEM), "a Totem");
        var yeti = (Minion)Core2026Proof.Add(me, Yeti); var ball = Core2026Proof.Add(me, Fireball); var theirs = (Minion)Core2026Proof.Add(op, Yeti);
        RoundTrip(g, "Stereo Totem", game =>
        {
            End(game);
            var y = At<Minion>(game, yeti);
            Check(y.AttackDamage == 6 && y.Health == 7 && Has(y, "ETC_105e") && !Has(At<IPlayable>(game, ball), "ETC_105e")
                && At<Minion>(game, theirs).AttackDamage == 4, "at the end of your turn: the minion in your hand +2/+2");
            End(game);
            Check(y.AttackDamage == 6 && At<Minion>(game, theirs).AttackDamage == 4, "not at the end of the opponent's turn");
        });
        var seen = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.SHAMAN, seed); var p = s.Player1;
            Play(s, p, "ETC_105");
            var x = (Minion)Core2026Proof.Add(p, Yeti); var y2 = (Minion)Core2026Proof.Add(p, Yeti);
            End(s);
            Check(x.AttackDamage + y2.AttackDamage == 10, "one minion");
            seen.Add(x.AttackDamage);
        }
        Check(seen.Count == 2, "random over seeds");
    }

    private static void Paparazzi()
    {
        Stats("ETC_326", 3, 3, 4);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        Play(g, me, "ETC_326");
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.Type == CardType.MINION && c.Rarity == Rarity.LEGENDARY
            && (c.Class == CardClass.HUNTER || c.Class == CardClass.NEUTRAL) && Pooled(c)) && offered.Select(c => c.Id).Distinct().Count() == 3,
            "Battlecry: Discover a Legendary minion (three different, Hunter or neutral, never a wave card)");
        var choice = me.Choice.Choices[1];
        RoundTrip(g, "Paparazzi", game => Pick(game, game.Player1, choice));
        Check(me.HandZone.Single().Id == choice && me.BoardZone.Count == 1 && g.Player2.HandZone.Count == 0, "the pick in your hand");
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var s = New(CardClass.HUNTER, seed); Play(s, s.Player1, "ETC_326");
            foreach (var c in Offered(s, s.Player1)) seen.Add(c.Id);
        }
        Check(seen.Count > 3, "random over seeds");
    }

    private static void LeadDancer()
    {
        Stats("ETC_328", 6, 4, 2);
        var g = WithDeck(CardClass.PALADIN, Golem, Crocolisk, Yeti);
        var me = g.Player1;
        var dancer = (Minion)Play(g, me, "ETC_328");
        Core2026Proof.Kill(g, dancer);
        Check(me.BoardZone.Single().Card.Id == Crocolisk && me.DeckZone.All(c => c.Card.Id != Crocolisk) && me.DeckZone.Count(c => c.Card.Id == Yeti) == 1,
            "Deathrattle: a minion from your deck with less Attack than 4 (the 2-Attack one, not 4 or 7)");
    }

    private static void HarmonicMood()
    {
        Stats("ETC_379", 2);
        Stats("ETC_379t", 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        Play(g, me, "ETC_379");
        Check(me.Hero.AttackDamage == 2 && me.Hero.Armor == 4 && op.Hero.AttackDamage == 0, "your hero +2 Attack; 4 Armor");
        End(g);
        Check(me.Hero[GameTag.ATK] == 0 && me.Hero.Armor == 4, "the Attack this turn only");
        var s = New(CardClass.DRUID); var p = s.Player1;
        var held = Core2026Proof.Add(p, "ETC_379");
        RoundTrip(s, "Harmonic Mood", game =>
        {
            End(game);
            Check(At<IPlayable>(game, held).Card.Id == "ETC_379", "the opponent's turn: no swap");
            End(game);
            var swapped = At<IPlayable>(game, held);
            Check(swapped.Card.Id == "ETC_379t", "your next turn: it swaps to Dissonant Mood");
            int armor = game.Player1.Hero.Armor;
            PlayHeld(game, game.Player1, swapped);
            Check(game.Player1.Hero.AttackDamage == 4 && game.Player1.Hero.Armor == armor + 2, "Dissonant Mood: +4 Attack; 2 Armor");
        });
        var h = New(CardClass.DRUID); var q = h.Player1; var mood = Core2026Proof.Add(q, "ETC_379");
        End(h); End(h);
        Check(mood.Card.Id == "ETC_379t" && q.HandZone.Contains(mood), "swapped");
        End(h); End(h);
        Check(mood.Card.Id == "ETC_379" && q.HandZone.Contains(mood), "and back on your turn after");
    }

    private static void Snakebite()
    {
        Stats("ETC_410", 2, 1, 1);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var alone = (Minion)Play(g, me, "ETC_410");
        Check(alone.AttackDamage == 1 && alone.Health == 1 && alone.IsRush, "no minion died: 1/1 Rush");
        Core2026Proof.Kill(g, Summon(me, Wisp)); Core2026Proof.Kill(g, Summon(op, Wisp)); Core2026Proof.Kill(g, Summon(op, Wisp));
        var big = (Minion)Play(g, me, "ETC_410");
        Check(big.AttackDamage == 4 && big.Health == 4 && Has(big, "ETC_410e") && alone.AttackDamage == 1, "three died this turn (either side): +3/+3");
        RoundTrip(g, "Snakebite", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, big).AttackDamage == 4 && At<Minion>(game, big).Health == 4, "lasting");
        });
        End(g); End(g);
        var later = (Minion)Play(g, me, "ETC_410");
        Check(later.AttackDamage == 1, "deaths of an earlier turn do not count");
    }

    private static void InstrumentTech()
    {
        Stats("ETC_418", 2, 1, 2);
        var g = WithDeck(CardClass.WARRIOR, Yeti, WarAxe);
        var me = g.Player1;
        Play(g, me, "ETC_418");
        Check(me.HandZone.Single().Card.Id == WarAxe && me.DeckZone.All(c => c.Card.Id == Yeti), "Battlecry: draw a weapon");
    }

    private static void StarPower()
    {
        Stats("JAM_002", 5);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var theirs = Enumerable.Range(0, 3).Select(_ => Summon(op, Golem)).ToArray(); var mine = Summon(me, Golem);
        Play(g, me, "JAM_002");
        Check(Taken(theirs) == 15 && op.Hero.Damage == 0 && mine.Damage == 0 && me.Hero.Damage == 0,
            "5, 4, 3, 2 and 1 damage to random enemy minions (15), not the heroes or yours");
        var sd = New(CardClass.DRUID); var p = sd.Player1;
        var golems = Enumerable.Range(0, 3).Select(_ => Summon(sd.Player2, Golem)).ToArray(); Summon(p, AzureDrake);
        Play(sd, p, "JAM_002");
        Check(Taken(golems) == 21, "Spell Damage +1: 6, 5, 4, 3, 2 and 1 (21)");
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 6; seed++)
        {
            var s = New(CardClass.DRUID, seed); var a = Summon(s.Player2, Golem); var b = Summon(s.Player2, Golem);
            Play(s, s.Player1, "JAM_002");
            Check(a.Damage + b.Damage == 14 || Dead(s.Player2, a) || Dead(s.Player2, b), "each wave a random enemy minion");
            seen.Add(a.Damage + "/" + b.Damage);
        }
        Check(seen.Count > 1, "random over seeds");
        var none = New(CardClass.DRUID); Play(none, none.Player1, "JAM_002");
        Check(none.Player2.Hero.Damage == 0, "no enemy minion: nothing");
    }

    private static void YellingYodeler()
    {
        Stats("JAM_005", 4, 3, 4);
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        var gnome = Summon(me, LeperGnome); var plain = Summon(me, Yeti); var theirs = Summon(op, LeperGnome);
        var yodeler = Core2026Proof.Add(me, "JAM_005");
        Check(CanTarget(me, yodeler, gnome) && !CanTarget(me, yodeler, plain) && !CanTarget(me, yodeler, theirs), "a friendly Deathrattle minion only");
        PlayHeld(g, me, yodeler, gnome);
        Check(op.Hero.Damage == 4 && me.Hero.Damage == 0 && me.BoardZone.Contains(gnome), "its Deathrattle twice (2 + 2), and it stays");
        var none = New(CardClass.DEATHKNIGHT); var y = Core2026Proof.Add(none.Player1, "JAM_005");
        Check(CanPlay(none.Player1, y), "no target: still playable");
    }

    private static void ColdFeet()
    {
        Stats("JAM_006", 2);
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        var theirs = Core2026Proof.Add(op, Yeti); var spell = Core2026Proof.Add(op, Fireball); var mine = Core2026Proof.Add(me, Yeti);
        Play(g, me, "JAM_006");
        RoundTrip(g, "Cold Feet", game =>
        {
            End(game);
            Check(At<IPlayable>(game, theirs).Cost == 9 && At<IPlayable>(game, spell).Cost == 4 && At<IPlayable>(game, mine).Cost == 4,
                "enemy minions cost (5) more next turn; not spells, not yours");
            End(game);
            Check(At<IPlayable>(game, theirs).Cost == 4, "gone after their turn");
        });
    }

    private static void JamSession()
    {
        Stats("JAM_013", 2);
        Check(Cards.FromId("JAM_013")[GameTag.OVERLOAD] == 1, "Overload (1)");
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var mine = Summon(me, Golem); var theirs = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, "JAM_013");
        Check(CanTarget(me, spell, yeti) && !CanTarget(me, spell, theirs) && !CanTarget(me, spell, me.Hero), "a friendly minion only");
        PlayHeld(g, me, spell, yeti);
        Check(yeti.AttackDamage == 7 && yeti.Health == 8 && yeti.Damage == 0 && mine.Damage == 1 && theirs.Damage == 1
            && op.Hero.Damage == 0 && me.Hero.Damage == 0 && me.OverloadOwed == 1, "+3/+3; 1 damage to all other minions; Overload (1)");
        RoundTrip(g, "Jam Session", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, yeti).AttackDamage == 7 && game.Player1.OverloadLocked == 1, "lasting; the Overload locks next turn");
        });
        Summon(me, AzureDrake);
        Play(g, me, "JAM_013", yeti);
        Check(mine.Damage == 3 && theirs.Damage == 3 && yeti.Damage == 0, "Spell Damage +1: 2");
    }

    private static void OneHitWonder()
    {
        Stats("JAM_021", 2, 2, 1);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var plain = (Minion)Play(g, me, "JAM_021");
        Check(plain.IsRush && !plain.Poisonous && plain.Card.IsRace(Race.UNDEAD), "Rush; an Undead; no Combo: not Poisonous");
        var c = New(CardClass.ROGUE); var p = c.Player1; var golem2 = Summon(c.Player2, Golem);
        Play(c, p, Wisp);
        var wonder = (Minion)Play(c, p, "JAM_021");
        Check(wonder.Poisonous, "Combo: Poisonous");
        RoundTrip(c, "One Hit Wonder", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, wonder), At<Minion>(game, golem2));
            Check(Dead(game.Player2, At<Minion>(game, golem2)), "it destroys the 7/7 it damages");
        });
    }

    private static void Fanboy()
    {
        Stats("JAM_027", 2, 2, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var wisp = Summon(me, Wisp); var theirs = Summon(op, Yeti);
        wisp.IsExhausted = true;
        var fan = Core2026Proof.Add(me, "JAM_027");
        Check(CanTargetOption(me, fan, wisp, 1) && !CanTargetOption(me, fan, theirs, 1) && !CanTargetOption(me, fan, theirs, 2),
            "either option: a friendly minion");
        PlayHeld(g, me, fan, wisp, 1);
        Check(wisp.AttackDamage == 3 && wisp.IsRush && Has(wisp, "JAM_027ae") && CanAttack(me, wisp, theirs) && !CanAttack(me, wisp, op.Hero),
            "Zok Rocks!: +2 Attack and Rush (it attacks a minion this turn)");
        var h = New(CardClass.DRUID); var p = h.Player1; var w2 = Summon(p, Wisp);
        PlayHeld(h, p, Core2026Proof.Add(p, "JAM_027"), w2, 2);
        Check(w2.Health == 3 && w2.HasLifeSteal && Has(w2, "JAM_027be") && w2.AttackDamage == 1, "Poison Bloom!: +2 Health and Lifesteal");
        RoundTrip(h, "Fanboy", game =>
        {
            End(game); End(game);
            var m = At<Minion>(game, w2);
            Check(m.Health == 3 && m.HasLifeSteal, "lasting");
        });
        var none = New(CardClass.DRUID); var alone = Core2026Proof.Add(none.Player1, "JAM_027");
        Check(CanPlay(none.Player1, alone), "no target: still playable");
    }

    private static bool CanTargetOption(Controller player, IPlayable source, ICharacter target, int option) => player.Options().Any(t =>
        t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target.Id && t.ChooseOne == option);

    private static void BloodTreant()
    {
        Stats("JAM_028", 5, 2, 2);
        var g = New(CardClass.DRUID); var me = g.Player1;
        me.BaseMana = 0; me.UsedMana = 0; me.TemporaryMana = 0;
        var treant = Core2026Proof.Add(me, "JAM_028");
        var task = me.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == treant.Id);
        Check(task != null && g.Process(task), "playable with no mana");
        Check(me.BoardZone.Single() == treant && me.Hero.Damage == 5 && me.UsedMana == 0, "costs 5 Health instead of Mana");
    }

    private static void SpeakerStomper()
    {
        Stats("JAM_034", 4, 4, 4);
        Check(Cards.FromId("JAM_034")[GameTag.TRADEABLE] == 1, "Tradeable");
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var spell = Core2026Proof.Add(op, Fireball); var minion = Core2026Proof.Add(op, Yeti); var mine = Core2026Proof.Add(me, Fireball);
        Play(g, me, "JAM_034");
        RoundTrip(g, "Speaker Stomper", game =>
        {
            End(game);
            Check(At<IPlayable>(game, spell).Cost == 6 && At<IPlayable>(game, minion).Cost == 4 && At<IPlayable>(game, mine).Cost == 4,
                "enemy spells cost (2) more next turn; not minions, not yours");
            End(game);
            Check(At<IPlayable>(game, spell).Cost == 4, "gone after their turn");
        });
    }

    // ------------------------------------------------------------------------------------------------ TITANS

    private static void FableStablehand()
    {
        Stats("TTN_080", 3, 3, 3);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        var alone = (Minion)Play(g, me, "TTN_080");
        Check(alone.AttackDamage == 3 && alone.Health == 3 && alone.IsRush, "no minion with 4 Attack: 3/3 Rush");
        var three = New(CardClass.HUNTER); Summon(three.Player1, Crocolisk); Summon(three.Player2, Golem);
        Check(((Minion)Play(three, three.Player1, "TTN_080")).AttackDamage == 3, "a 2-Attack minion, or the opponent's 7-Attack one: no");
        var four = New(CardClass.HUNTER); Summon(four.Player1, Yeti);
        var up = (Minion)Play(four, four.Player1, "TTN_080");
        Check(up.AttackDamage == 5 && up.Health == 5 && Has(up, "TTN_080e1"), "a friendly 4-Attack minion: +2/+2");
        RoundTrip(four, "Fable Stablehand", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, up).AttackDamage == 5, "lasting");
        });
    }

    private static void ThornveilTentacle()
    {
        Stats("TTN_456", 2, 2, 2);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.WARLOCK, seed); var me = g.Player1; var op = g.Player2;
            var a = Summon(op, Golem); var b = Summon(op, Golem); var mine = Summon(me, Golem);
            var tentacle = (Minion)Play(g, me, "TTN_456");
            Check(tentacle.HasLifeSteal && a.Damage + b.Damage == 2 && op.Hero.Damage == 0 && mine.Damage == 0, "Lifesteal; 2 damage to a random enemy minion");
            seen.Add(a.Damage == 2 ? "a" : "b");
        }
        Check(seen.Count == 2, "random over seeds");
        var none = New(CardClass.WARLOCK); Play(none, none.Player1, "TTN_456");
        Check(none.Player2.Hero.Damage == 0, "no enemy minion: not the hero");
    }

    private static void Minotauren()
    {
        Stats("TTN_466", 6, 5, 5);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var bull = (Minion)Play(g, me, "TTN_466");
        Check(bull.IsRush && !bull.HasTaunt, "Rush, not Taunt");
        RoundTrip(g, "Minotauren", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, bull), At<Minion>(game, golem));
            Check(At<Minion>(game, golem).Damage == 5 && game.Player1.Hero.Armor == 5 && game.Player2.Hero.Armor == 0,
                "gain Armor equal to the damage it deals (5)");
        });
    }

    private static void CraftsmansHammer()
    {
        Stats("TTN_467", 4, 3, 3);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Play(g, me, "TTN_467");
        Check(me.Hero.Weapon?.Card.Id == "TTN_467", "a weapon");
        RoundTrip(g, "Craftsman's Hammer", game =>
        {
            HeroAttack(game, game.Player1, game.Player2.Hero);
            Check(game.Player1.Hero.Armor == 4 && game.Player2.Hero.Damage == 3, "whenever your hero attacks: 4 Armor");
        });
        var golem = Summon(me, Golem);
        End(g);
        int armor = me.Hero.Armor;
        Play(g, op, WarAxe);
        HeroAttack(g, op, golem);
        Check(golem.Damage == 3 && me.Hero.Armor == armor && op.Hero.Armor == 0, "not when the opponent's hero attacks");
    }

    private static void ContainmentUnit()
    {
        Stats("TTN_700", 7, 6, 6);
        Check(Cards.FromId("TTN_700").Modular && Cards.FromId("TTN_700").IsRace(Race.MECHANICAL), "a Magnetic Mech");
        var costs = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1;
            var unit = (Minion)Play(g, me, "TTN_700");
            Check(unit.AttackDamage == 6 && unit.Health == 6 && me.BoardZone.Count == 1, "alone: a 6/6 on the board");
            Core2026Proof.Kill(g, unit);
            var summoned = me.BoardZone.First();
            Check(summoned.Card.Cost == 8 && summoned.Card.Type == CardType.MINION && me.BoardZone.All(x => Pooled(x.Card)) && g.Player2.BoardZone.Count == 0,
                "Deathrattle: a random 8-Cost minion for you, never a wave card");
            costs.Add(summoned.Card.Id);
        }
        Check(costs.Count > 1, "random over seeds");
        var m = New(CardClass.MAGE); var p = m.Player1;
        var mech = Summon(p, AnnoyOTron);
        var held = Core2026Proof.Add(p, "TTN_700");
        p.BaseMana = 10; p.UsedMana = 0;
        var left = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id && t is PlayCardTask play && play.ZonePosition == 0);
        Check(left != null && m.Process(left), "played on the left of the Mech");
        Check(p.BoardZone.Single() == mech && mech.AttackDamage == 7 && mech.Health == 8 && Has(mech, "TTN_700e1") && mech.HasDeathrattle,
            "Magnetic: the Mech gets +6/+6 and its Deathrattle");
        RoundTrip(m, "Containment Unit", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, mech));
            Check(game.Player1.BoardZone.First().Card.Cost == 8 && game.Player1.BoardZone.All(x => x.Card.Id != AnnoyOTron),
                "the magnetized Mech's Deathrattle: a random 8-Cost minion");
        });
    }

    private static void RavenousKraken()
    {
        Stats("TTN_754", 3, 2, 5);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Golem);
        Play(g, me, Moonfire, yeti);
        var kraken = Core2026Proof.Add(me, "TTN_754");
        Check(CanTarget(me, kraken, yeti) && !CanTarget(me, kraken, theirs), "a friendly minion only");
        PlayHeld(g, me, kraken, yeti);
        Check(Dead(me, yeti) && me.BoardZone.Single() == kraken && op.BoardZone.Count == 1, "Battlecry: destroy it");
        RoundTrip(g, "Ravenous Kraken", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, kraken));
            var copy = game.Player1.BoardZone.Single();
            Check(copy.Card.Id == Yeti && game.Player1.BoardZone.Count == 1 && game.Player2.BoardZone.Count == 1, "Deathrattle: one copy of it");
        });
        var none = New(CardClass.MAGE); var p = none.Player1;
        var alone = (Minion)Play(none, p, "TTN_754");
        Core2026Proof.Kill(none, alone);
        Check(p.BoardZone.Count == 0, "no target: nothing to copy");
    }

    private static void TroggExile()
    {
        Stats("TTN_832", 3, 4, 4);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var trogg = (Minion)Play(g, me, "TTN_832");
        Check(trogg.IsRush && me.Hero.Damage == 4 && op.Hero.Damage == 0, "Rush; Battlecry: 4 damage to your hero");
    }

    private static void Thorim()
    {
        Stats("TTN_835", 3, 3, 4);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        me.OverloadLocked = 2;
        Play(g, me, LightningBolt, op.Hero);
        Check(me.OverloadLocked == 2 && me.OverloadOwed == 1, "2 locked, 1 owed");
        int deck = me.DeckZone.Count, hand = me.HandZone.Count;
        Play(g, me, "TTN_835");
        Check(me.OverloadLocked == 0 && me.OverloadOwed == 0 && me.HandZone.Count == hand + 3 && me.DeckZone.Count == deck - 3
            && op.HandZone.Count == 0, "Battlecry: unlock the Overloaded crystals (locked and owed); draw that many (3)");
        var none = New(CardClass.SHAMAN); var p = none.Player1; int d = p.DeckZone.Count;
        Play(none, p, "TTN_835");
        Check(p.HandZone.Count == 0 && p.DeckZone.Count == d, "nothing Overloaded: no draw");
    }

    private static void InventorsAura()
    {
        Stats("TTN_854", 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var mech = Core2026Proof.Add(me, AnnoyOTron); var yeti = Core2026Proof.Add(me, Yeti); var theirs = Core2026Proof.Add(op, AnnoyOTron);
        Play(g, me, "TTN_854");
        Check(me.SecretZone.Auras.Any(s => s.Card.Id == "TTN_854"), "a timed Aura in play: " + string.Join(",", me.SecretZone.Select(s => s.Card.Id)));
        Check(mech.Cost == 1 && yeti.Cost == 4 && theirs.Cost == 2,
            "your Mechs cost (1) less (not other minions, not the opponent's): " + mech.Cost + " " + yeti.Cost + " " + theirs.Cost);
        RoundTrip(g, "Inventor's Aura", game =>
        {
            End(game);
            Check(game.Player1.SecretZone.Auras.Any(s => s.Card.Id == "TTN_854"), "one of your turns");
            End(game);
            Check(At<IPlayable>(game, mech).Cost == 1 && game.Player1.SecretZone.Auras.Any(s => s.Card.Id == "TTN_854"), "still on your second turn");
            End(game);
            Check(!game.Player1.SecretZone.Auras.Any(s => s.Card.Id == "TTN_854"), "gone after two of your turns");
            End(game);
            Check(At<IPlayable>(game, mech).Cost == 2, "the cost back");
        });
    }

    private static void Aerosoilizer()
    {
        Stats("YOG_403", 3, 2, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var left = Summon(me, Wisp);
        var soil = (Minion)Play(g, me, "YOG_403");
        var board = me.BoardZone.ToList();
        Check(board.Count == 3 && board[board.IndexOf(soil) + 1].Card.Id == "EX1_158t" && board[board.IndexOf(soil) + 1].AttackDamage == 2
            && board[board.IndexOf(soil) + 1].Health == 2 && op.BoardZone.Count == 0, "Battlecry: a 2/2 Treant on its right");
        Core2026Proof.Kill(g, soil);
        Check(me.BoardZone.Count(m => m.Card.Id == "EX1_158t") == 2 && me.BoardZone.Contains(left) && op.BoardZone.Count == 0, "Deathrattle: another one");
    }
}
