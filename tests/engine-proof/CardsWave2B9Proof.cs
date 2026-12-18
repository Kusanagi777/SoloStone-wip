using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B9 (CardSets/Standard/Wave2BadlandsCardsGen.cs, Wave2WorkshopCardsGen.cs, Wave2PerilsCardsGen.cs,
// Wave2SpaceCardsGen.cs): Showdown in the Badlands, Whizbang's Workshop, Perils in Paradise, The Great Dark Beyond and Caverns of Time
// with their mini-sets, and the hidden Core copy of Menagerie Jug. Each card is played in a match and its effect checked: damage and
// its targets (with Spell Damage where the card is a spell and its row says so, and without it where it does not), random targets and
// random summons across seeds, split damage, stats and keywords, summons by id, copies, draws, costs in hand (adaptive, a lasting
// discount until the next Combo card, a discount on a drawn card), the Hero Power's cost, Combo, Outcast, Echo, Discover and its pool,
// Temporary cards, Dormant, Reborn given on play, a Health swap, a weapon's Deathrattle and buff, a timed Aura spell, mana refreshed,
// deathrattles, triggers on the right side, and for a card with a trigger, an aura, a lasting enchantment or a pending choice a clone
// and snapshot round trip. The copy that is a reprint row (Reprints.ApplyAdded) plays its original's case under its own id (and
// CardsWave2Proof.Reprints plays it against the original).
internal static class CardsWave2B9Proof
{
    private static readonly string[] Batch =
    {
        "CORE_WON_142", "DEEP_003", "DEEP_030", "DEEP_034", "GDB_320", "GDB_457", "GDB_864", "GDB_875", "GDB_877", "GDB_883",
        "GDB_902", "MIS_100", "MIS_314", "MIS_705", "MIS_903", "TOY_000", "TOY_006", "TOY_028", "TOY_356", "TOY_381", "TOY_500",
        "TOY_503", "TOY_514", "TOY_516", "TOY_517", "TOY_605", "TOY_606", "TOY_642", "TOY_644", "TOY_646", "TOY_670", "TOY_714",
        "TOY_808", "TOY_877", "TOY_883", "TOY_895", "TOY_908", "VAC_327", "VAC_330", "VAC_430", "VAC_436", "VAC_460", "VAC_512",
        "VAC_915", "VAC_934", "VAC_958", "WON_052", "WON_142", "WORK_005", "WORK_009", "WORK_010", "WW_080", "WW_300", "WW_336",
        "WW_351", "WW_366", "WW_391", "WW_406", "WW_410", "WW_423", "WW_427", "WW_435", "WW_807", "WW_818", "WW_820", "WW_826",
    };

    [GroupProof("cards-wave2-b9")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B9 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("DEEP_034", "GIL_645"), ("TOY_000", "UNG_928"), ("TOY_503", "BOT_224"), ("TOY_517", "GIL_580"),
            ("VAC_512", "AT_026"), ("VAC_958", "TRL_306"), ("WW_391", "EX1_575") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B9", Batch, new (string, Action)[]
        {
            ("WON_142", () => MenagerieJug("WON_142")), ("CORE_WON_142", () => Copy("CORE_WON_142", "WON_142", MenagerieJug)),
            ("WON_052", BronzeDragonknight),
            ("DEEP_003", ShimmerShot), ("DEEP_030", ElementiumGeode), ("DEEP_034", ShaleSpider),
            ("WW_080", AmphibiousElixir), ("WW_300", TrapdoorSpider), ("WW_336", PrismaticBeam), ("WW_351", CattleRustler),
            ("WW_366", LivingHorizon), ("WW_391", GoldPanner), ("WW_406", MidnightWolf), ("WW_410", TripleSevens),
            ("WW_423", SaloonBrewmaster), ("WW_427", SunsetVolley), ("WW_435", BunnyStomper), ("WW_807", MessengerBuzzard),
            ("WW_818", CactusConstruct), ("WW_820", SpinetailDrake), ("WW_826", DesertNestmatron),
            ("MIS_100", HelmOfHumiliation), ("MIS_314", BuildingBlockGolem), ("MIS_705", StandardizedPack), ("MIS_903", DubiousPurchase),
            ("TOY_000", TarSlime), ("TOY_006", ScarabKeychain), ("TOY_028", SpiritOfTheTeam), ("TOY_356", Toyrannosaurus),
            ("TOY_381", PapercraftAngel), ("TOY_500", BakingSodaVolcano), ("TOY_503", ShiningSentinel), ("TOY_514", ThistleTeaSet),
            ("TOY_516", BargainBinBuccaneer), ("TOY_517", PluckyPaintfin), ("TOY_605", QualityAssurance), ("TOY_606", TestingDummy),
            ("TOY_642", BallHog), ("TOY_644", RedCard), ("TOY_646", Messmaker), ("TOY_670", GigglingToymaker),
            ("TOY_714", FlyOffTheShelves), ("TOY_808", CraftersAura), ("TOY_877", WishUponAStar), ("TOY_883", TableFlip),
            ("TOY_895", OrigamiCrane), ("TOY_908", Fireworker),
            ("VAC_327", Cryopractor), ("VAC_330", MetalDetector), ("VAC_430", BloodsailRecruiter), ("VAC_436", BrittleboneBuccaneer),
            ("VAC_460", OhManager), ("VAC_512", BrainMasseuse), ("VAC_915", PowerSpike), ("VAC_934", BeachedWhale),
            ("VAC_958", AdaptiveAmalgam), ("WORK_005", SharpShipment), ("WORK_009", ImployeeOfTheMonth), ("WORK_010", TravelSecurity),
            ("GDB_320", EredarBrute), ("GDB_457", Lightspeed), ("GDB_864", FirstContact), ("GDB_875", SpacerockCollector),
            ("GDB_877", EscapePod), ("GDB_883", DistressSignal), ("GDB_902", Infiltrate),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword, cost 4
    private const string Golem = "CS2_186"; // 7/7, cost 7
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast, cost 2
    private const string CoreHound = "CS2_201"; // 9/5 Beast, cost 7
    private const string AzureDrake = "EX1_284"; // 4/5 (37.0 rebalance; was 4/4) Dragon, Spell Damage +1, cost 5
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // 6 damage, a Mage spell, cost 4
    private const string Moonfire = "CS2_008"; // 1 damage, cost 0
    private const string Eviscerate = "EX1_124"; // a Combo spell, cost 2
    private const string LeperGnome = "EX1_029"; // 1/1, Deathrattle: 2 damage to the enemy hero
    private const string AnnoyOTron = "GVG_085"; // 1/2 Mech with Taunt and Divine Shield, cost 2
    private const string Shieldmasta = "CS2_179"; // 3/5 Taunt, cost 4
    private const string Footman = "CS1_042"; // 1/2 Taunt, cost 1
    private const string Gryphon = "DRG_010"; // 4/1 Beast with Rush, cost 3
    private const string FireFly = "UNG_809"; // 1/2 Elemental, cost 1
    private const string Ooze = "EX1_066"; // destroys the enemy weapon
    private const string MurlocRaider = "CS2_168"; // 2/1 Murloc, cost 1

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

    private static void Pick(Game game, Controller player, int choice) => Check(game.Process(ChooseTask.Pick(player, choice)), "pick accepted");

    private static Card[] Offered(Game game, Controller player) =>
        player.Choice?.Choices.Select(id => game.IdEntityDic[id].Card).ToArray() ?? Array.Empty<Card>();

    private static int Taken(IEnumerable<ICharacter> characters) => characters.Sum(c => c.Damage);

    // Plays a held card with this target without the cost check of PlayHeld (a card that refreshes mana pays less in the end).
    private static void PlayFree(Game game, Controller player, IPlayable source, ICharacter target = null)
    {
        player.BaseMana = 10; player.UsedMana = 0; player.TemporaryMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id
            && t.Target?.Id == target?.Id);
        Check(task != null && game.Process(task), "legal play: " + source.Card.Id);
    }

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

    // A Discover: three different offers that each pass the test, never a wave card; the pick goes to the hand, with a pending-choice
    // round trip; the offers vary over seeds.
    private static void Discovers(string id, CardClass cls, Func<Card, bool> offer, string what, Action<Game, Controller, IPlayable> after = null,
        Func<Game, Controller, ICharacter> target = null)
    {
        var g = New(cls); var me = g.Player1;
        Play(g, me, id, target?.Invoke(g, me));
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => offer(c) && Pooled(c)) && offered.Select(c => c.Id).Distinct().Count() == 3,
            id + ": Discover " + what + " (three different, never a wave card): " + string.Join(",", offered.Select(c => c.Id)));
        var choice = me.Choice.Choices[1];
        RoundTrip(g, id + " (pending choice)", game => Pick(game, game.Player1, choice));
        var picked = (IPlayable)g.IdEntityDic[choice];
        Check(picked.Zone == me.HandZone && g.Player2.HandZone.Count == 0, id + ": the pick in your hand");
        after?.Invoke(g, me, picked);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var s = New(cls, seed); Play(s, s.Player1, id, target?.Invoke(s, s.Player1));
            foreach (var c in Offered(s, s.Player1)) seen.Add(c.Id);
        }
        Check(seen.Count > 3, id + ": random over seeds");
    }

    // Minions a case puts on the board itself (never counted as a random summon).
    private static readonly HashSet<string> Placed = new HashSet<string> { Golem, AzureDrake };

    // Plays the card into this board position.
    private static IPlayable PlayAt(Game game, Controller player, string id, int position)
    {
        var source = Core2026Proof.Add(player, id);
        player.BaseMana = 10; player.UsedMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id
            && t is PlayCardTask play && play.ZonePosition == position);
        Check(task != null && game.Process(task), "played at " + position + ": " + id);
        return source;
    }

    // A random summon for you: of this Cost, never a wave card; and it varies over seeds.
    private static void SummonsRandom(Action<Game, Controller> play, int count, int cost, string label)
    {
        var ids = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1;
            int before = me.BoardZone.Count;
            var mine = me.BoardZone.ToArray();
            play(g, me);
            var made = me.BoardZone.Where(m => !mine.Contains(m) && !AddedCards.Contains(m.Card.Id) && !Placed.Contains(m.Card.Id)).ToArray();
            Check(made.Length == count && made.All(m => m.Card.Cost == cost && m.Card.Type == CardType.MINION && Pooled(m.Card))
                && g.Player2.BoardZone.All(m => !made.Contains(m)),
                label + ": " + count + " random " + cost + "-Cost minion(s) for you, never a wave card: " + string.Join(",", made.Select(m => m.Card.Id)));
            foreach (var m in made) ids.Add(m.Card.Id);
        }
        Check(ids.Count > 1, label + ": random over seeds");
    }

    // ------------------------------------------------------------------------------------------------ Caverns of Time

    private static void MenagerieJug(string id)
    {
        Stats(id, 5, 3, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var beast = Summon(me, Crocolisk); var mech = Summon(me, AnnoyOTron); var dragon = Summon(me, AzureDrake);
        var plain = Summon(me, Yeti); var theirs = Summon(op, Crocolisk);
        var jug = (Minion)Play(g, me, id);
        Check(beast.AttackDamage == 4 && beast.Health == 5 && mech.AttackDamage == 3 && mech.Health == 4 && dragon.AttackDamage == 6
            && dragon.Health == 7 && plain.AttackDamage == 4 && jug.AttackDamage == 3 && theirs.AttackDamage == 2,
            "Battlecry: three friendly minions of different types +2/+2 (not one without a type, not the opponent's)");
        Check(Has(beast, "WON_142e"), "WON_142e");
        RoundTrip(g, id, game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, beast).AttackDamage == 4 && At<Minion>(game, dragon).Health == 7, "lasting");
        });
        var picked = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.MAGE, seed); var p = s.Player1;
            var a = Summon(p, Crocolisk); var b = Summon(p, CoreHound); var m = Summon(p, AnnoyOTron);
            Play(s, p, id);
            Check(m.AttackDamage == 3 && (a.AttackDamage == 4) != (b.AttackDamage == 11), "two Beasts and a Mech: the Mech and one Beast");
            picked.Add(a.AttackDamage == 4 ? 0 : 1);
        }
        Check(picked.Count == 2, "random over seeds");
        // Four minions of four different types: only three of them (the case above has three typed minions, so it alone does
        // not tell 3 from a larger number).
        var four = New(CardClass.MAGE); var f = four.Player1;
        var typed = new[] { Summon(f, Crocolisk), Summon(f, AnnoyOTron), Summon(f, AzureDrake), Summon(f, MurlocRaider) };
        Check(typed[3].Card.IsRace(Race.MURLOC), "a Murloc");
        Play(four, f, id);
        Check(typed.Count(m => Has(m, "WON_142e")) == 3, "four different types: three minions, not four");
    }

    private static void BronzeDragonknight()
    {
        Stats("WON_052", 4, 3, 5);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        var knight = Core2026Proof.Add(me, "WON_052");
        Check(PoweredUp.HasCondition(knight.Card) && !PoweredUp.IsMet(knight), "no glow with 3 Attack");
        PlayHeld(g, me, knight);
        Check(me.BoardZone.Count == 1 && ((Minion)knight).HasTaunt, "3 Attack: no copy; Taunt");
        var b = New(CardClass.PRIEST); var p = b.Player1;
        var left = Summon(p, Wisp);
        var big = (Minion)Core2026Proof.Add(p, "WON_052");
        big.AttackDamage = 5;
        Check(PoweredUp.IsMet(big), "glow with 5 Attack in hand");
        PlayHeld(b, p, big);
        var board = p.BoardZone.ToList();
        Check(board.Count == 3 && board[board.IndexOf(big) + 1].Card.Id == "WON_052" && b.Player2.BoardZone.Count == 0,
            "5 Attack: a copy of it on its right");
        var four = New(CardClass.PRIEST); var q = four.Player1;
        var held = (Minion)Core2026Proof.Add(q, "WON_052"); held.AttackDamage = 4;
        PlayHeld(four, q, held);
        Check(q.BoardZone.Count == 1, "4 Attack: no copy");
    }

    // ------------------------------------------------------------------------------------------------ Showdown in the Badlands

    private static void ShimmerShot()
    {
        Stats("DEEP_003", 1);
        SummonsRandom((g, me) => {
            var golem = Summon(g.Player2, Golem);
            Play(g, me, "DEEP_003", golem);
            Check(golem.Damage == 1, "1 damage");
        }, 1, 1, "Shimmer Shot");
        SummonsRandom((g, me) => {
            Summon(me, AzureDrake);
            Play(g, me, "DEEP_003", g.Player2.Hero);
            Check(g.Player2.Hero.Damage == 2, "Spell Damage +1: 2 damage (any character)");
        }, 1, 2, "Shimmer Shot with Spell Damage");
    }

    private static void ElementiumGeode()
    {
        Stats("DEEP_030", 2, 2, 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        int deck = me.DeckZone.Count;
        var geode = (Minion)Play(g, me, "DEEP_030");
        Check(me.HandZone.Count == 1 && me.DeckZone.Count == deck - 1 && me.Hero.Damage == 2 && op.Hero.Damage == 0 && op.HandZone.Count == 0,
            "Battlecry: draw a card, 2 damage to your hero");
        Check(geode.Card.IsRace(Race.ELEMENTAL) && geode.HasDeathrattle, "an Elemental with a Deathrattle");
        Core2026Proof.Kill(g, geode);
        Check(me.HandZone.Count == 2 && me.Hero.Damage == 4 && op.Hero.Damage == 0, "Deathrattle: again");
    }

    private static void ShaleSpider()
    {
        Stats("DEEP_034", 2, 3, 2);
        var g = New(CardClass.MAGE); var me = g.Player1;
        Play(g, me, FireFly);
        int hand = me.HandZone.Count;
        Play(g, me, "DEEP_034");
        Check(me.HandZone.Count == hand, "an Elemental played this turn only: no draw");
        End(g); End(g);
        hand = me.HandZone.Count;
        Play(g, me, "DEEP_034");
        Check(me.HandZone.Count == hand + 1, "an Elemental played last turn: draw a card");
        var none = New(CardClass.MAGE); var p = none.Player1;
        End(none); End(none);
        hand = p.HandZone.Count;
        Play(none, p, "DEEP_034");
        Check(p.HandZone.Count == hand, "none played last turn: no draw");
    }

    private static void AmphibiousElixir()
    {
        Stats("WW_080", 2);
        Discovers("WW_080", CardClass.SHAMAN, c => c.Type == CardType.SPELL, "a spell", target: (g, me) => { me.Hero.Damage = 10; return me.Hero; });
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var yeti = Summon(g.Player2, Yeti); yeti.Damage = 4; me.Hero.Damage = 8;
        Play(g, me, "WW_080", me.Hero);
        Check(me.Hero.Damage == 3 && yeti.Damage == 4 && me.Choice != null, "restore 5 Health to the target, then Discover");
        var any = New(CardClass.SHAMAN); var minion = Summon(any.Player2, Yeti); minion.Damage = 4;
        Play(any, any.Player1, "WW_080", minion);
        Check(minion.Damage == 0, "any character");
    }

    private static void TrapdoorSpider()
    {
        Stats("WW_300", 2, 1, 2);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var spider = (Minion)Play(g, me, "WW_300");
        Check(spider.HasStealth && spider.Poisonous && spider.Card.IsRace(Race.BEAST), "Stealth, Poisonous, a Beast");
        var mine = (Minion)Play(g, me, Golem);
        Check(mine.Damage == 0 && spider.Damage == 0 && spider.HasStealth, "your own play: no attack");
        End(g);
        RoundTrip(g, "Trapdoor Spider", game =>
        {
            var theirs = (Minion)Play(game, game.Player2, Yeti);
            var s = At<Minion>(game, spider);
            Check(Dead(game.Player2, theirs) && Dead(game.Player1, s) && game.Player2.Hero.Damage == 0,
                "after the opponent plays a minion, it attacks it (Poisonous kills it; 4 damage kills the spider)");
        });
        var hero = New(CardClass.HUNTER); var p = hero.Player1;
        var spider2 = (Minion)Play(hero, p, "WW_300");
        End(hero);
        var footman = (Minion)Play(hero, hero.Player2, Footman);
        Check(Dead(hero.Player2, footman) && spider2.Damage == 1 && !spider2.HasStealth && hero.Player2.Hero.Damage == 0,
            "the played minion, not the hero; attacking loses Stealth");
        Play(hero, hero.Player2, Fireball, p.Hero);
        Check(spider2.Damage == 1, "a spell: no attack");
    }

    private static void PrismaticBeam()
    {
        Stats("WW_336", 7);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var beam = Core2026Proof.Add(me, "WW_336");
        Summon(me, Yeti);
        Check(beam.Cost == 7, "no enemy minion: 7");
        var a = Summon(op, Golem); var b = Summon(op, Golem); var mine = me.BoardZone.Single();
        Check(beam.Cost == 5, "two enemy minions: 5 (yours do not count)");
        RoundTrip(g, "Prismatic Beam (in hand)", game =>
        {
            Summon(game.Player2, Wisp);
            Check(At<IPlayable>(game, beam).Cost == 4, "three enemy minions: 4");
        });
        PlayHeld(g, me, beam);
        Check(a.Damage == 3 && b.Damage == 3 && op.Hero.Damage == 3 && mine.Damage == 0 && me.Hero.Damage == 0, "3 damage to all enemies");
        var sd = New(CardClass.PRIEST); var p = sd.Player1; Summon(p, AzureDrake); var c = Summon(sd.Player2, Golem);
        Play(sd, p, "WW_336");
        Check(c.Damage == 4 && sd.Player2.Hero.Damage == 4, "Spell Damage +1: 4");
    }

    private static void CattleRustler()
    {
        Stats("WW_351", 5, 3, 4);
        var g = WithDeck(CardClass.HUNTER, Golem, CoreHound);
        var me = g.Player1;
        Play(g, me, "WW_351");
        var drawn = me.HandZone.Single();
        Check(drawn.Card.Id == CoreHound && drawn.Cost == 4 && Has(drawn, "WW_351e") && me.DeckZone.All(c => c.Card.Id == Golem),
            "Battlecry: draw a Beast (not the other minions); it costs (3) less");
        RoundTrip(g, "Cattle Rustler", game =>
        {
            End(game); End(game);
            Check(At<IPlayable>(game, drawn).Cost == 4, "lasting");
        });
        var none = WithDeck(CardClass.HUNTER, Golem);
        Play(none, none.Player1, "WW_351");
        Check(none.Player1.HandZone.Count == 0, "no Beast: no draw");
    }

    private static void LivingHorizon()
    {
        Stats("WW_366", 10, 4, 6);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        var horizon = Core2026Proof.Add(me, "WW_366");
        Check(horizon.Cost == 10, "alone in hand: 10");
        Core2026Proof.Add(me, Wisp); Core2026Proof.Add(me, Moonfire); Core2026Proof.Add(me, Yeti);
        Core2026Proof.Add(g.Player2, Yeti);
        g.AuraUpdate();
        Check(horizon.Cost == 7, "three other cards in your hand: 7 (the opponent's do not count)");
        RoundTrip(g, "Living Horizon (in hand)", game =>
        {
            PlayHeld(game, game.Player1, game.Player1.HandZone.First(c => c.Card.Id == Wisp));
            Check(At<IPlayable>(game, horizon).Cost == 8, "one card fewer: 8");
        });
        PlayHeld(g, me, horizon);
        Check(((Minion)horizon).HasTaunt && ((Minion)horizon).HasDivineShield, "Taunt, Divine Shield");
    }

    private static void GoldPanner()
    {
        Stats("WW_391", 2, 1, 2);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        Play(g, me, "WW_391");
        RoundTrip(g, "Gold Panner", game =>
        {
            int hand = game.Player1.HandZone.Count;
            End(game);
            Check(game.Player1.HandZone.Count == hand + 1, "the end of your turn: draw a card");
            int theirs = game.Player2.HandZone.Count, mine = game.Player1.HandZone.Count;
            End(game);
            Check(game.Player1.HandZone.Count == mine + 1 && game.Player2.HandZone.Count == theirs, "not at the end of the opponent's turn (your turn draw only)");
        });
    }

    private static void MidnightWolf()
    {
        Stats("WW_406", 6, 6, 6);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1;
        Core2026Proof.Add(me, Wisp); var middle = Core2026Proof.Add(me, "WW_406"); Core2026Proof.Add(me, Wisp);
        Check(!OutcastRules.AtEdge(middle), "in the middle of the hand");
        PlayHeld(g, me, middle);
        Check(me.BoardZone.Count == 1 && ((Minion)middle).IsRush && ((Minion)middle).Card.IsRace(Race.BEAST), "not Outcast: no copy; Rush, a Beast");
        var e = New(CardClass.DEMONHUNTER); var p = e.Player1;
        var left = Summon(p, Wisp);
        Core2026Proof.Add(p, Wisp); var edge = Core2026Proof.Add(p, "WW_406");
        Check(OutcastRules.AtEdge(edge), "at the edge of the hand");
        PlayHeld(e, p, edge);
        var board = p.BoardZone.ToList();
        Check(board.Count == 3 && board[board.IndexOf((Minion)edge) + 1].Card.Id == "WW_406" && e.Player2.BoardZone.Count == 0,
            "Outcast: a copy of it on its right");
    }

    private static void TripleSevens()
    {
        Stats("WW_410", 7);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem); var mine = Summon(me, Golem);
        var spell = Core2026Proof.Add(me, "WW_410");
        Check(!CanTarget(me, spell, op.Hero) && CanTarget(me, spell, mine), "a minion, either side");
        int deck = me.DeckZone.Count;
        PlayHeld(g, me, spell, golem);
        Check(Dead(op, golem) && me.HandZone.Count == 7 && me.DeckZone.Count == deck - 7 && op.HandZone.Count == 0,
            "7 damage to a minion; draw 7 cards");
        var sd = New(CardClass.ROGUE); var p = sd.Player1; Summon(p, AzureDrake); var big = Summon(sd.Player2, Golem);
        big.BaseHealth = 9;
        Play(sd, p, "WW_410", big);
        Check(big.Damage == 8, "Spell Damage +1: 8");
    }

    private static void SaloonBrewmaster()
    {
        Stats("WW_423", 2, 2, 2);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        var brew = Core2026Proof.Add(me, "WW_423");
        Check(CanTarget(me, brew, yeti) && !CanTarget(me, brew, theirs), "a friendly minion only");
        PlayHeld(g, me, brew, yeti);
        Check(yeti.Zone == me.HandZone && Has(yeti, "WW_423e") && yeti.AttackDamage == 6 && yeti.Health == 7 && op.BoardZone.Count == 1,
            "Battlecry: return it to your hand with +2/+2");
        RoundTrip(g, "Saloon Brewmaster", game =>
        {
            var held = At<Minion>(game, yeti);
            PlayHeld(game, game.Player1, held);
            Check(held.AttackDamage == 6 && held.Health == 7, "the buff stays when it is played again");
        });
        var none = New(CardClass.MAGE); var p = none.Player1;
        Play(none, p, "WW_423");
        Check(p.BoardZone.Count == 1, "no friendly minion: still playable");
    }

    private static void SunsetVolley()
    {
        Stats("WW_427", 9);
        var hit = new HashSet<string>();
        SummonsRandom((g, me) => {
            var op = g.Player2;
            var a = Summon(op, Golem); var b = Summon(op, Golem); var mine = Summon(me, Golem);
            me.Hero.Damage = 0;
            Play(g, me, "WW_427");
            Check(Taken(new ICharacter[] { op.Hero, a, b }) == 10 && mine.Damage == 0 && me.Hero.Damage == 0,
                "10 damage randomly split among all enemies (not yours)");
            if (op.Hero.Damage > 0) hit.Add("hero");
            if (a.Damage + b.Damage > 0) hit.Add("minion");
        }, 1, 10, "Sunset Volley");
        Check(hit.Count == 2, "the hero and minions are hit");
        var sd = New(CardClass.HUNTER); var p = sd.Player1; Summon(p, AzureDrake); var c = Summon(sd.Player2, Golem); c.BaseHealth = 20;
        Play(sd, p, "WW_427");
        Check(Taken(new ICharacter[] { sd.Player2.Hero, c }) == 11, "Spell Damage +1: 11");
    }

    private static void BunnyStomper()
    {
        Stats("WW_435", 2, 1, 3);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var stomper = (Minion)Play(g, me, "WW_435");
        var croc = (Minion)Play(g, me, Crocolisk); var yeti = (Minion)Play(g, me, Yeti);
        var foe = Summon(op, Golem); var theirs = Summon(op, Crocolisk);
        Check(stomper.IsRush && croc.IsRush && !yeti.IsRush && Has(croc, "WW_435e") && !Has(theirs, "WW_435e"),
            "your Beasts have Rush (itself too), not other minions, not the opponent's");
        Check(CanAttack(me, croc, foe) && !CanAttack(me, croc, op.Hero) && !CanAttack(me, yeti, foe), "Rush: a minion this turn, not the hero");
        RoundTrip(g, "Bunny Stomper", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, stomper));
            Check(!Has(At<Minion>(game, croc), "WW_435e"), "gone when it dies");
        });
    }

    private static void MessengerBuzzard()
    {
        Stats("WW_807", 2, 1, 2);
        var g = WithDeck(CardClass.HUNTER, Golem, Crocolisk);
        var me = g.Player1; var op = g.Player2;
        var yeti = Core2026Proof.Add(me, Yeti); var spell = Core2026Proof.Add(me, Fireball); var theirs = (Minion)Core2026Proof.Add(op, Yeti);
        var buzzard = (Minion)Play(g, me, "WW_807");
        Core2026Proof.Kill(g, buzzard);
        var drawn = me.HandZone.Single(c => c.Card.Id == Crocolisk);
        Check(me.DeckZone.All(c => c.Card.Id == Golem) && ((Minion)drawn).AttackDamage == 3 && ((Minion)drawn).Health == 4
            && ((Minion)yeti).AttackDamage == 5 && Has(yeti, "WW_807e") && !Has(spell, "WW_807e") && theirs.AttackDamage == 4,
            "Deathrattle: draw a Beast, then minions in your hand +1/+1 (the drawn one too; not spells, not the opponent's)");
        RoundTrip(g, "Messenger Buzzard", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, (Minion)yeti).AttackDamage == 5, "lasting");
        });
        var none = WithDeck(CardClass.HUNTER, Golem);
        var held = (Minion)Core2026Proof.Add(none.Player1, Yeti);
        Core2026Proof.Kill(none, (Minion)Play(none, none.Player1, "WW_807"));
        Check(none.Player1.HandZone.Count == 1 && held.AttackDamage == 5, "no Beast in the deck: no draw, the buff still");
    }

    private static void CactusConstruct()
    {
        Stats("WW_818", 1);
        Discovers("WW_818", CardClass.PALADIN, c => c.Type == CardType.MINION && c.Cost == 2, "a 2-Cost minion", (g, me, picked) =>
        {
            var copy = me.BoardZone.Single();
            Check(copy.Card.Id == picked.Card.Id && copy.AttackDamage == 1 && copy.Health == 2 && copy.Id != picked.Id && Has(copy, "WW_818e")
                && g.Player2.BoardZone.Count == 0, "a 1/2 copy of it summoned for you");
            RoundTrip(g, "Cactus Construct", game =>
            {
                End(game); End(game);
                Check(At<Minion>(game, copy).AttackDamage == 1 && At<Minion>(game, copy).Health == 2, "lasting");
            });
        });
        var full = New(CardClass.PALADIN); var p = full.Player1;
        for (int i = 0; i < 7; i++) Summon(p, Wisp);
        Play(full, p, "WW_818");
        Pick(full, p, p.Choice.Choices[0]);
        Check(p.HandZone.Count == 1 && p.BoardZone.Count == 7, "a full board: the pick only");
    }

    private static void SpinetailDrake()
    {
        Stats("WW_820", 4, 5, 4);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem); var mine = Summon(me, Golem);
        var drake = Core2026Proof.Add(me, "WW_820");
        Check(!CanTarget(me, drake, foe), "no Dragon in hand: no target");
        PlayHeld(g, me, drake);
        Check(foe.Damage == 0 && mine.Damage == 0, "no Dragon: nothing");
        var d = New(CardClass.PALADIN); var p = d.Player1; var o = d.Player2;
        var enemy = Summon(o, Golem); var friend = Summon(p, Golem);
        Core2026Proof.Add(p, AzureDrake);
        var held = Core2026Proof.Add(p, "WW_820");
        Check(CanTarget(p, held, enemy) && !CanTarget(p, held, friend) && !CanTarget(p, held, o.Hero), "holding a Dragon: an enemy minion");
        PlayHeld(d, p, held, enemy);
        Check(enemy.Damage == 5 && friend.Damage == 0, "5 damage");
    }

    private static void DesertNestmatron()
    {
        Stats("WW_826", 4, 3, 5);
        var g = New(CardClass.DRUID); var me = g.Player1;
        var nest = Core2026Proof.Add(me, "WW_826");
        Check(!PoweredUp.IsMet(nest), "no other Dragon: no glow");
        PlayFree(g, me, nest);
        Check(me.UsedMana == 4 && ((Minion)nest).HasTaunt, "no Dragon in hand: no refresh; Taunt");
        var d = New(CardClass.DRUID); var p = d.Player1;
        Core2026Proof.Add(p, AzureDrake);
        var held = Core2026Proof.Add(p, "WW_826");
        Check(PoweredUp.IsMet(held), "holding a Dragon: glow");
        p.BaseMana = 10; p.UsedMana = 5;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id);
        Check(d.Process(task) && p.UsedMana == 5, "holding a Dragon: 4 Mana Crystals refreshed (5 used, 4 paid, 4 refreshed)");
        var low = New(CardClass.DRUID); var q = low.Player1;
        Core2026Proof.Add(q, AzureDrake);
        var h = Core2026Proof.Add(q, "WW_826");
        PlayFree(low, q, h);
        Check(q.UsedMana == 0, "never below 0");
        Check(Cards.FromId("WW_826").IsRace(Race.DRAGON), "a Dragon itself: it needs another one");
    }

    // ------------------------------------------------------------------------------------------------ Whizbang's Workshop

    private static void HelmOfHumiliation()
    {
        Stats("MIS_100", 4);
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var yeti = (Minion)Core2026Proof.Add(me, Yeti); var spell = Core2026Proof.Add(me, Fireball); var theirs = (Minion)Core2026Proof.Add(op, Yeti);
        Play(g, me, "MIS_100", golem);
        Check(golem.AttackDamage == 2 && golem.Health == 2 && Has(golem, "MIS_100e"), "a minion -5/-5");
        Check(yeti.AttackDamage == 9 && yeti.Health == 10 && Has(yeti, "MIS_100e1") && !Has(spell, "MIS_100e1") && theirs.AttackDamage == 4,
            "a random minion in your hand +5/+5 (not a spell, not the opponent's)");
        RoundTrip(g, "Helm of Humiliation", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, golem).AttackDamage == 2 && At<Minion>(game, yeti).AttackDamage == 9, "lasting");
        });
        var picked = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.DEATHKNIGHT, seed); var p = s.Player1;
            var a = (Minion)Core2026Proof.Add(p, Yeti); var b = (Minion)Core2026Proof.Add(p, Golem);
            var target = Summon(s.Player2, Golem);
            Play(s, p, "MIS_100", target);
            Check((a.AttackDamage == 9) != (b.AttackDamage == 12), "one of them");
            picked.Add(a.AttackDamage == 9 ? 0 : 1);
        }
        Check(picked.Count == 2, "random over seeds");
        var small = New(CardClass.DEATHKNIGHT); var wisp = Summon(small.Player1, Wisp);
        Play(small, small.Player1, "MIS_100", wisp);
        Check(Dead(small.Player1, wisp), "a 1/1: dies");
    }

    private static void BuildingBlockGolem()
    {
        Stats("MIS_314", 5, 6, 3);
        Check(Cards.FromId("MIS_314")[GameTag.RUSH] == 1, "Rush");
        SummonsRandom((g, me) => {
            var golem = (Minion)Play(g, me, "MIS_314");
            Check(golem.IsRush, "Rush");
            Core2026Proof.Kill(g, golem);
        }, 3, 1, "Building-Block Golem's Deathrattle");
    }

    private static void StandardizedPack()
    {
        Stats("MIS_705", 1);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 3; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1;
            Play(g, me, "MIS_705");
            var made = me.HandZone.ToArray();
            Check(made.Length == 5 && made.All(c => c.Card.Type == CardType.MINION && c.Card[GameTag.TAUNT] == 1 && Pooled(c.Card)
                && TemporaryRules.IsTemporary(c)) && g.Player2.HandZone.Count == 0,
                "five random Taunt minions in your hand, Temporary, never a wave card: " + string.Join(",", made.Select(c => c.Card.Id)));
            foreach (var c in made) seen.Add(c.Card.Id);
            if (seed == 1)
                RoundTrip(g, "Standardized Pack", game =>
                {
                    End(game);
                    Check(game.Player1.HandZone.Count == 0, "Temporary: discarded at the end of your turn");
                });
        }
        Check(seen.Count > 5, "random over seeds");
    }

    private static void DubiousPurchase()
    {
        Stats("MIS_903", 4);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem); var mine = Summon(me, Golem);
        Play(g, me, "MIS_903");
        Check(me.HandZone.Count == 3 && op.BoardZone.Count == 1 && me.BoardZone.Count == 1, "no Combo: draw 3 cards, no destroy");
        var killed = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.ROGUE, seed); var p = s.Player1; var o = s.Player2;
            var a = Summon(o, Golem); var b = Summon(o, Yeti); var m = Summon(p, Golem);
            Play(s, p, Wisp);
            Play(s, p, "MIS_903");
            Check(p.HandZone.Count == 3 && o.BoardZone.Count == 1 && p.BoardZone.Contains(m), "Combo: draw 3 and destroy a random enemy minion");
            killed.Add(Dead(o, a) ? 0 : 1);
        }
        Check(killed.Count == 2, "random over seeds");
    }

    private static void TarSlime()
    {
        Stats("TOY_000", 1, 0, 3);
        var g = New(CardClass.MAGE); var me = g.Player1;
        var slime = (Minion)Play(g, me, "TOY_000");
        Check(slime.AttackDamage == 0 && slime.HasTaunt && slime.Card.IsRace(Race.ELEMENTAL), "your turn: 0 Attack; Taunt; an Elemental");
        RoundTrip(g, "Tar Slime", game =>
        {
            End(game);
            Check(At<Minion>(game, slime).AttackDamage == 2, "the opponent's turn: +2 Attack");
            End(game);
            Check(At<Minion>(game, slime).AttackDamage == 0, "your turn again: 0");
        });
    }

    private static void ScarabKeychain()
    {
        Stats("TOY_006", 1, 1, 1);
        Discovers("TOY_006", CardClass.PRIEST, c => c.Cost == 2 && (c.Class == CardClass.PRIEST || c.Class == CardClass.NEUTRAL), "a 2-Cost card (your class or neutral)");
        Check(Cards.FromId("TOY_006").IsRace(Race.BEAST), "a Beast");
    }

    private static void SpiritOfTheTeam()
    {
        Stats("TOY_028", 2, 0, 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1;
        var spirit = (Minion)Play(g, me, "TOY_028");
        Check(spirit.HasStealth && me.Hero.AttackDamage == 2, "Stealth; your hero has +2 Attack on your turn");
        RoundTrip(g, "Spirit of the Team", game =>
        {
            End(game);
            Check(game.Player1.Hero.AttackDamage == 0 && At<Minion>(game, spirit).HasStealth, "the opponent's turn: no Attack; still Stealthed");
            Check(game.Player2.Hero.AttackDamage == 0, "not the opponent's hero");
            End(game);
            Check(game.Player1.Hero.AttackDamage == 2 && !At<Minion>(game, spirit).HasStealth, "your next turn: +2 again; Stealth for 1 turn only");
        });
    }

    private static void Toyrannosaurus()
    {
        Stats("TOY_356", 7, 7, 7);
        var hit = new HashSet<string>();
        for (int seed = 1; seed <= 10; seed++)
        {
            var g = New(CardClass.HUNTER, seed); var me = g.Player1; var op = g.Player2;
            var rex = (Minion)Play(g, me, "TOY_356");
            Check(rex.IsRush && rex.Card.IsRace(Race.BEAST), "Rush, a Beast");
            var foe = Summon(op, Golem); var mine = Summon(me, Golem);
            Core2026Proof.Kill(g, rex);
            Check(op.Hero.Damage + foe.Damage == 7 && mine.Damage == 0 && me.Hero.Damage == 0, "Deathrattle: 7 damage to a random enemy");
            hit.Add(op.Hero.Damage > 0 ? "hero" : "minion");
        }
        Check(hit.Count == 2, "random over seeds (hero and minion)");
    }

    private static void PapercraftAngel()
    {
        Stats("TOY_381", 2, 2, 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        Check(me.Hero.HeroPower.Cost == 2, "Hero Power 2");
        var angel = (Minion)Play(g, me, "TOY_381");
        Check(me.Hero.HeroPower.Cost == 0 && op.Hero.HeroPower.Cost == 2, "your Hero Power costs (0); not the opponent's");
        RoundTrip(g, "Papercraft Angel", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, angel));
            Check(game.Player1.Hero.HeroPower.Cost == 2, "gone when it dies");
        });
    }

    private static void BakingSodaVolcano()
    {
        Stats("TOY_500", 4);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Golem); var b = Summon(op, Golem); var c = Summon(me, Golem); c.BaseHealth = 20; a.BaseHealth = 20; b.BaseHealth = 20;
        me.Hero.Damage = 20;
        Play(g, me, "TOY_500");
        Check(Taken(new ICharacter[] { a, b, c }) == 10 && op.Hero.Damage == 0, "10 damage randomly split among all minions (not the heroes)");
        Check(me.Hero.Damage == 10 && me.OverloadOwed == 1, "Lifesteal heals 10; Overload (1)");
        bool mine = false, theirs = false;
        for (int seed = 1; seed <= 4; seed++)
        {
            var s = New(CardClass.SHAMAN, seed); var x = Summon(s.Player2, Golem); var y = Summon(s.Player1, Golem);
            x.BaseHealth = 20; y.BaseHealth = 20;
            Play(s, s.Player1, "TOY_500");
            mine |= y.Damage > 0; theirs |= x.Damage > 0;
        }
        Check(mine && theirs, "both sides' minions are hit");
        var sd = New(CardClass.SHAMAN); var p = sd.Player1; var drake = Summon(p, AzureDrake); drake.BaseHealth = 30;
        Play(sd, p, "TOY_500");
        Check(drake.Damage == 11, "Spell Damage +1: 11");
    }

    private static void ShiningSentinel()
    {
        Stats("TOY_503", 7, 3, 7);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var sentinel = (Minion)Play(g, me, "TOY_503");
        var board = me.BoardZone.ToList();
        var copy = board[board.IndexOf(sentinel) + 1];
        Check(board.Count == 2 && copy.Card.Id == "TOY_503" && g.Player2.BoardZone.Count == 0, "Battlecry: a copy of it on its right");
        Check(sentinel.HasTaunt && copy.HasTaunt && sentinel.CantBeTargetedBySpells && sentinel.CantBeTargetedByHeroPowers, "Taunt, Elusive");
        Check(!CanTarget(g.Player1, Core2026Proof.Add(me, Fireball), sentinel), "Elusive: no spell targets it");
    }

    private static void ThistleTeaSet()
    {
        Stats("TOY_514", 2);
        Discovers("TOY_514", CardClass.ROGUE, c => c.Type == CardType.SPELL && c.Class != CardClass.ROGUE && c.Class != CardClass.NEUTRAL,
            "a spell from another class", (g, me, picked) =>
            Check(me.HandZone.Count == 2 && me.HandZone.All(c => c.Card.Id == picked.Card.Id), "and a copy of it"));
    }

    private static void BargainBinBuccaneer()
    {
        Stats("TOY_516", 3, 3, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        var first = (Minion)Play(g, me, "TOY_516");
        Check(me.BoardZone.Count == 1 && first.IsRush && first.Card.IsRace(Race.PIRATE), "no Combo: no copy; Rush, a Pirate");
        var c = New(CardClass.ROGUE); var p = c.Player1;
        Play(c, p, Wisp);
        var buc = (Minion)Play(c, p, "TOY_516");
        var board = p.BoardZone.ToList();
        Check(board.Count == 3 && board[board.IndexOf(buc) + 1].Card.Id == "TOY_516" && c.Player2.BoardZone.Count == 0,
            "Combo: a copy of it on its right");
    }

    private static void PluckyPaintfin()
    {
        Stats("TOY_517", 3, 2, 3);
        var g = WithDeck(CardClass.MAGE, Yeti, Gryphon);
        var me = g.Player1;
        var fin = (Minion)Play(g, me, "TOY_517");
        Check(me.HandZone.Single().Card.Id == Gryphon && me.DeckZone.All(c => c.Card.Id == Yeti), "Battlecry: draw a Rush minion");
        Check(fin.Poisonous && fin.Card.IsRace(Race.MURLOC), "Poisonous, a Murloc");
        var golem = Summon(g.Player2, Golem);
        End(g); End(g);
        Check(g.Process(MinionAttackTask.Any(me, fin, golem)) && Dead(g.Player2, golem), "Poisonous: kills a 7/7 it damages");
    }

    private static void QualityAssurance()
    {
        Stats("TOY_605", 2);
        var g = WithDeck(CardClass.WARRIOR, Yeti, Shieldmasta, Golem, Footman, Shieldmasta);
        var me = g.Player1;
        Play(g, me, "TOY_605");
        Check(me.HandZone.Count == 2 && me.HandZone.All(c => c.Card[GameTag.TAUNT] == 1) && me.DeckZone.Count(c => c.Card[GameTag.TAUNT] == 1) == 1,
            "draw 2 Taunt minions (not the others)");
        var none = WithDeck(CardClass.WARRIOR, Yeti);
        Play(none, none.Player1, "TOY_605");
        Check(none.Player1.HandZone.Count == 0, "no Taunt minion: no draw");
    }

    private static void TestingDummy()
    {
        Stats("TOY_606", 6, 4, 8);
        bool both = false;
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1; var op = g.Player2;
            var dummy = (Minion)Play(g, me, "TOY_606");
            Check(dummy.HasTaunt && dummy.Card.IsRace(Race.MECHANICAL), "Taunt, a Mech");
            var a = Summon(op, Golem); var b = Summon(op, Golem); var mine = Summon(me, Golem);
            Core2026Proof.Kill(g, dummy);
            Check(a.Damage + b.Damage == 8 && op.Hero.Damage == 0 && mine.Damage == 0 && me.Hero.Damage == 0,
                "Deathrattle: 8 damage randomly split among enemy minions (not heroes, not yours)");
            both |= a.Damage > 0 && b.Damage > 0;
        }
        Check(both, "split among them");
    }

    private static void BallHog()
    {
        Stats("TOY_642", 4, 3, 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10;
        Summon(me, AzureDrake);
        var low = Summon(op, Yeti); var high = Summon(op, Golem); var mine = Summon(me, Wisp);
        var hog = (Minion)Play(g, me, "TOY_642");
        Check(low.Damage == 3 && high.Damage == 0 && op.Hero.Damage == 0 && mine.Damage == 0, "Battlecry: 3 damage to the lowest Health enemy (no Spell Damage)");
        Check(me.Hero.Damage == 7, "Lifesteal: 3");
        Core2026Proof.Kill(g, hog);
        Check(Dead(op, low) && high.Damage == 0 && me.Hero.Damage == 4, "Deathrattle: again (the 4/2 Yeti dies); Lifesteal heals from the graveyard too");
        var face = New(CardClass.DEMONHUNTER); var f = face.Player1; face.Player2.Hero.Damage = 26;
        var big = Summon(face.Player2, Golem);
        Play(face, f, "TOY_642");
        Check(face.Player2.Hero.Damage == 29 && big.Damage == 0, "the hero when it has the lowest Health");
        var tie = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.DEMONHUNTER, seed); var a = Summon(s.Player2, Crocolisk); var b = Summon(s.Player2, Crocolisk);
            Play(s, s.Player1, "TOY_642");
            tie.Add(Dead(s.Player2, a) ? 0 : 1);
        }
        Check(tie.Count == 2, "random among ties");
    }

    private static void RedCard()
    {
        Stats("TOY_644", 1);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem); var mine = Summon(me, Yeti); mine.IsExhausted = false;
        var card = Core2026Proof.Add(me, "TOY_644");
        Check(CanTarget(me, card, golem) && CanTarget(me, card, mine) && !CanTarget(me, card, op.Hero), "a minion, either side");
        PlayHeld(g, me, card, golem);
        Check(golem.IsDormant && Has(golem, "JAIL_997e3") && !CanAttack(me, mine, golem) && CanAttack(me, mine, op.Hero), "Dormant (JAIL_997e3): it cannot be attacked");
        RoundTrip(g, "Red Card", game =>
        {
            var target = At<Minion>(game, golem);
            End(game);
            Check(target.IsDormant && !game.Player2.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == target.Id),
                "Dormant on its owner's next turn (1 of 2): it cannot attack");
            End(game);
            Check(target.IsDormant, "still Dormant on your turn");
            End(game);
            Check(!target.IsDormant && !Has(target, "JAIL_997e3") && !target.Untouchable, "awake at the start of its owner's second turn (JAIL_997's clock)");
        });
        var own = New(CardClass.DEMONHUNTER); var p = own.Player1; var friend = Summon(p, Yeti);
        Play(own, p, "TOY_644", friend);
        Check(friend.IsDormant, "a friendly minion too");
    }

    private static void Messmaker()
    {
        Stats("TOY_646", 3, 1, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var mess = (Minion)Play(g, me, "TOY_646");
        Check(mess.HasTaunt && mess.HasLifeSteal, "Lifesteal, Taunt");
        var a = Summon(op, Golem); var b = Summon(op, Yeti); var mine = Summon(me, Golem);
        me.Hero.Damage = 10;
        Core2026Proof.Kill(g, mess);
        Check(a.Damage == 1 && b.Damage == 1 && op.Hero.Damage == 1 && mine.Damage == 0, "Deathrattle: 1 damage to all enemies");
        Check(me.Hero.Damage == 7, "Lifesteal: 3 healed");
    }

    private static void GigglingToymaker()
    {
        Stats("TOY_670", 4, 2, 1);
        var g = New(CardClass.MAGE); var me = g.Player1;
        var maker = (Minion)Play(g, me, "TOY_670");
        Core2026Proof.Kill(g, maker);
        Check(me.BoardZone.Count == 2 && me.BoardZone.All(m => m.Card.Id == "CORE_GVG_085" && m.AttackDamage == 1 && m.Health == 2
            && m.HasTaunt && m.HasDivineShield && m.Card.IsRace(Race.MECHANICAL)) && g.Player2.BoardZone.Count == 0,
            "Deathrattle: two 1/2 Mechs with Taunt and Divine Shield for you");
    }

    private static void FlyOffTheShelves()
    {
        Stats("TOY_714", 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Golem); var mine = Summon(me, Golem);
        Play(g, me, "TOY_714");
        Check(a.Damage == 1 && mine.Damage == 0 && op.Hero.Damage == 0, "no Dragon: 1 damage to all enemy minions once");
        var d = New(CardClass.PRIEST); var p = d.Player1;
        var b = Summon(d.Player2, Golem); var c = Summon(d.Player2, Yeti);
        Core2026Proof.Add(p, AzureDrake); Core2026Proof.Add(p, AzureDrake); Core2026Proof.Add(p, Crocolisk);
        Core2026Proof.Add(d.Player2, AzureDrake);
        Play(d, p, "TOY_714");
        Check(b.Damage == 3 && c.Damage == 3 && d.Player2.Hero.Damage == 0, "two Dragons in your hand: repeat twice (the opponent's do not count)");
        var sd = New(CardClass.PRIEST); var q = sd.Player1; Summon(q, AzureDrake); Core2026Proof.Add(q, AzureDrake);
        var e = Summon(sd.Player2, Golem);
        Play(sd, q, "TOY_714");
        Check(e.Damage == 4, "Spell Damage +1 on each wave: 2 + 2");
    }

    private static void CraftersAura()
    {
        Stats("TOY_808", 7);
        var g = New(CardClass.PALADIN); var me = g.Player1;
        Play(g, me, "TOY_808");
        Check(me.SecretZone.Auras.Any(s => s.Card.Id == "TOY_808") && me.BoardZone.Count == 0, "a timed Aura in play: " + string.Join(",", me.SecretZone.Select(s => s.Card.Id)));
        RoundTrip(g, "Crafter's Aura", game =>
        {
            var p = game.Player1;
            End(game);
            Check(p.BoardZone.Count == 1 && p.BoardZone.All(m => m.Card.Cost == 6 && Pooled(m.Card)) && game.Player2.BoardZone.Count == 0,
                "the end of your turn: a random 6-Cost minion for you");
            End(game);
            Check(p.BoardZone.Count == 1, "not at the end of the opponent's turn");
            End(game); End(game); End(game);
            Check(p.BoardZone.Count == 3 && !p.SecretZone.Auras.Any(s => s.Card.Id == "TOY_808"), "3 of your turns, then gone");
            End(game); End(game);
            Check(p.BoardZone.Count == 3, "no more");
        });
        SummonsRandom((s, p) => { Play(s, p, "TOY_808"); End(s); }, 1, 6, "Crafter's Aura");
    }

    private static void WishUponAStar()
    {
        Stats("TOY_877", 7);
        var g = WithDeck(CardClass.SHAMAN, Golem, Yeti);
        var me = g.Player1; var op = g.Player2;
        var board = Summon(me, Yeti); var hand = (Minion)Core2026Proof.Add(me, Yeti); var spell = Core2026Proof.Add(me, Fireball);
        var deck = (Minion)me.DeckZone.First(c => c.Card.Id == Yeti);
        var theirs = Summon(op, Yeti);
        Play(g, me, "TOY_877");
        Check(new[] { board, hand, deck }.All(m => m.AttackDamage == 6 && m.Health == 8 && Has(m, "TOY_877e1")) && me.DeckZone.All(c => Has(c, "TOY_877e1"))
            && !Has(spell, "TOY_877e1") && theirs.AttackDamage == 4, "+2/+3 to all minions in your hand, deck and battlefield (not the opponent's)");
        RoundTrip(g, "Wish Upon a Star", game =>
        {
            End(game); End(game);
            Check(game.Player1.HandZone.Any(c => c.Card.Id == Yeti && ((Minion)c).AttackDamage == 6), "lasting");
        });
    }

    private static void TableFlip()
    {
        Stats("TOY_883", 10);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var flip = Core2026Proof.Add(me, "TOY_883");
        Check(flip.Cost == 10, "alone: 10");
        Core2026Proof.Add(me, Wisp); Core2026Proof.Add(me, Wisp); Core2026Proof.Add(me, Wisp); Core2026Proof.Add(op, Wisp);
        g.AuraUpdate();
        Check(flip.Cost == 7, "three other cards in your hand: 7");
        RoundTrip(g, "Table Flip (in hand)", game =>
        {
            PlayHeld(game, game.Player1, game.Player1.HandZone.First(c => c.Card.Id == Wisp));
            Check(At<IPlayable>(game, flip).Cost == 8, "one card fewer: 8");
        });
        var a = Summon(op, Golem); var mine = Summon(me, Golem);
        PlayHeld(g, me, flip);
        Check(a.Damage == 3 && mine.Damage == 0 && op.Hero.Damage == 0, "3 damage to all enemy minions");
        var sd = New(CardClass.WARLOCK); var p = sd.Player1; Summon(p, AzureDrake); var b = Summon(sd.Player2, Golem);
        Play(sd, p, "TOY_883");
        Check(b.Damage == 4, "Spell Damage +1: 4");
    }

    private static void OrigamiCrane()
    {
        Stats("TOY_895", 4, 4, 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var crane = (Minion)Core2026Proof.Add(me, "TOY_895");
        Check(CanTarget(me, crane, golem) && !CanTarget(me, crane, op.Hero), "a minion");
        PlayHeld(g, me, crane, golem);
        Check(crane.Health == 7 && crane.AttackDamage == 4 && golem.Health == 1 && golem.AttackDamage == 7 && Has(golem, "TOY_895e")
            && crane.HasTaunt, "Battlecry: swap Health with it; Taunt");
        RoundTrip(g, "Origami Crane", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, crane).Health == 7 && At<Minion>(game, golem).Health == 1, "lasting");
        });
        var none = New(CardClass.MAGE); Play(none, none.Player1, "TOY_895");
        Check(none.Player1.BoardZone.Single().Health == 1, "no other minion: playable, nothing");
        // The Health it has now, not its maximum: a 7/7 with 3 damage gives the crane 4, and is left with 1 undamaged.
        var hurt = New(CardClass.MAGE); var h = hurt.Player1;
        var damaged = Summon(hurt.Player2, Golem); damaged.Damage = 3;
        var paper = (Minion)Play(hurt, h, "TOY_895", damaged);
        Check(paper.Health == 4 && damaged.Health == 1 && damaged.Damage == 0, "a damaged minion: its current Health is swapped");
    }

    private static void Fireworker()
    {
        Stats("TOY_908", 5, 5, 5);
        var g = New(CardClass.WARRIOR); var me = g.Player1;
        var worker = (Minion)Play(g, me, "TOY_908");
        Check(worker.Card.IsRace(Race.MECHANICAL), "a Mech");
        Core2026Proof.Kill(g, worker);
        Check(me.BoardZone.Count == 2 && me.BoardZone.All(m => m.Card.Id == "GVG_110t") && g.Player2.BoardZone.Count == 0,
            "Deathrattle: two Boom Bots for you");
    }

    // ------------------------------------------------------------------------------------------------ Perils in Paradise

    private static void Cryopractor()
    {
        Stats("VAC_327", 3, 3, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti); var mine = Summon(me, Yeti);
        var cryo = (Minion)Core2026Proof.Add(me, "VAC_327");
        Check(CanTarget(me, cryo, yeti) && CanTarget(me, cryo, mine) && !CanTarget(me, cryo, op.Hero), "a minion, either side");
        PlayHeld(g, me, cryo, yeti);
        Check(yeti.AttackDamage == 7 && yeti.Health == 8 && yeti.IsFrozen && Has(yeti, "VAC_327e") && !mine.IsFrozen && !cryo.IsFrozen,
            "Battlecry: +3/+3 and Freeze it");
        RoundTrip(g, "Cryopractor", game =>
        {
            End(game);
            var target = At<Minion>(game, yeti);
            Check(target.IsFrozen && !game.Player2.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == target.Id),
                "frozen: it cannot attack on its owner's turn");
        });
        var none = New(CardClass.MAGE); Play(none, none.Player1, "VAC_327");
        Check(none.Player1.BoardZone.Count == 1, "no minion: still playable");
    }

    private static void MetalDetector()
    {
        Stats("VAC_330", 3, 3, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        Play(g, me, "VAC_330");
        Check(me.Hero.Weapon?.Card.Id == "VAC_330" && me.Hero.Weapon.AttackDamage == 3 && me.Hero.Weapon.Durability == 2, "a 3/2 weapon");
        End(g);
        Play(g, g.Player2, Ooze);
        Check(me.Hero.Weapon == null && me.HandZone.Single().Card.Id == "GAME_005" && g.Player2.HandZone.All(c => c.Card.Id != "GAME_005"),
            "Deathrattle: a Coin for you");
    }

    private static void BloodsailRecruiter()
    {
        Stats("VAC_430", 2, 4, 1);
        Discovers("VAC_430", CardClass.ROGUE, c => c.Type == CardType.MINION && c.IsRace(Race.PIRATE)
            && (c.Class == CardClass.ROGUE || c.Class == CardClass.NEUTRAL), "a Pirate (your class or neutral)");
    }

    private static void BrittleboneBuccaneer()
    {
        Stats("VAC_436", 2, 1, 4);
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        Play(g, me, "VAC_436");
        var yeti = (Minion)Play(g, me, Yeti);
        var summoned = Summon(me, LeperGnome);
        Check(yeti[GameTag.REBORN] == 0 && summoned[GameTag.REBORN] == 0, "not a minion without a Deathrattle; not one summoned");
        var gnome = (Minion)Play(g, me, LeperGnome);
        Check(gnome[GameTag.REBORN] == 1, "you play a Deathrattle minion: it gets Reborn");
        RoundTrip(g, "Brittlebone Buccaneer", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, gnome));
            var back = game.Player1.BoardZone.Where(m => m.Card.Id == LeperGnome).ToArray();
            Check(back.Length == 2 && back.Any(m => m.Health == 1 && m[GameTag.REBORN] == 0) && game.Player2.Hero.Damage == 2, "Reborn: it comes back with 1 Health");
            End(game);
            var theirs = (Minion)Play(game, game.Player2, LeperGnome);
            Check(theirs[GameTag.REBORN] == 0, "the opponent's plays do not count");
        });
    }

    private static void OhManager()
    {
        Stats("VAC_460", 2);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        Play(g, me, "VAC_460", golem);
        Check(golem.Damage == 2 && me.HandZone.Count == 0, "no Combo: 2 damage, no Coin");
        var c = New(CardClass.ROGUE); var p = c.Player1;
        Play(c, p, Wisp);
        Play(c, p, "VAC_460", c.Player2.Hero);
        Check(c.Player2.Hero.Damage == 2 && p.HandZone.Single().Card.Id == "GAME_005", "Combo: 2 damage and a Coin (any character)");
        var sd = New(CardClass.ROGUE); var q = sd.Player1; Summon(q, AzureDrake);
        Play(sd, q, "VAC_460", sd.Player2.Hero);
        Check(sd.Player2.Hero.Damage == 3, "Spell Damage +1: 3");
        Play(sd, q, "VAC_460", sd.Player2.Hero);
        Check(sd.Player2.Hero.Damage == 6 && q.HandZone.Single().Card.Id == "GAME_005", "Combo with Spell Damage +1: 3 and a Coin");
    }

    private static void BrainMasseuse()
    {
        Stats("VAC_512", 1, 2, 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var masseuse = (Minion)Play(g, me, "VAC_512");
        Check(masseuse.Card.IsRace(Race.UNDEAD), "an Undead");
        RoundTrip(g, "Brain Masseuse", game =>
        {
            Play(game, game.Player1, Moonfire, At<Minion>(game, masseuse));
            Check(game.Player1.Hero.Damage == 1 && game.Player2.Hero.Damage == 0, "it takes 1 damage: 1 to your hero too");
            End(game);
            Play(game, game.Player2, Fireball, At<Minion>(game, masseuse));
            Check(game.Player1.Hero.Damage == 7, "6 more on the opponent's turn: 6 to your hero (the damage dealt, not its Health)");
        });
    }

    private static void PowerSpike()
    {
        Stats("VAC_915", 6);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem); var mine = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        Play(g, me, "VAC_915", foe);
        Check(foe.Damage == 4 && mine.AttackDamage == 8 && mine.Health == 9 && Has(mine, "VAC_915e") && theirs.AttackDamage == 4,
            "4 damage; a random friendly minion +4/+4");
        RoundTrip(g, "Power Spike", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, mine).AttackDamage == 8, "lasting");
        });
        var picked = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var s = New(CardClass.PALADIN, seed); var p = s.Player1;
            var a = Summon(p, Yeti); var b = Summon(p, Golem); var enemy = Summon(s.Player2, Yeti);
            Play(s, p, "VAC_915", s.Player2.Hero);
            Check(s.Player2.Hero.Damage == 4 && (a.AttackDamage == 8) != (b.AttackDamage == 11) && enemy.AttackDamage == 4,
                "one of them, never an enemy minion (any character is a target)");
            picked.Add(a.AttackDamage == 8 ? 0 : 1);
        }
        Check(picked.Count == 2, "random over seeds");
        var sd = New(CardClass.PALADIN); var q = sd.Player1; Summon(q, AzureDrake);
        Play(sd, q, "VAC_915", sd.Player2.Hero);
        Check(sd.Player2.Hero.Damage == 5, "Spell Damage +1: 5");
    }

    private static void BeachedWhale()
    {
        Stats("VAC_934", 7, 4, 20);
        var g = New(CardClass.MAGE); var me = g.Player1;
        var whale = (Minion)Play(g, me, "VAC_934");
        Check(whale.Damage == 10 && whale.Health == 10 && whale.HasTaunt && whale.Card.IsRace(Race.BEAST) && me.Hero.Damage == 0,
            "Battlecry: 10 damage to itself; Taunt");
    }

    private static void AdaptiveAmalgam()
    {
        Stats("VAC_958", 1, 1, 2);
        var card = Cards.FromId("VAC_958");
        Check(new[] { Race.BEAST, Race.DEMON, Race.DRAGON, Race.ELEMENTAL, Race.MECHANICAL, Race.MURLOC, Race.PIRATE, Race.UNDEAD }.All(card.IsRace),
            "every minion type");
        var g = New(CardClass.MAGE); var me = g.Player1;
        var amalgam = (Minion)Play(g, me, "VAC_958");
        Play(g, me, "CS2_236", amalgam); // Divine Spirit: a lasting enchantment
        int deck = me.DeckZone.Count;
        Core2026Proof.Kill(g, amalgam);
        var shuffled = me.DeckZone.Single(c => c.Card.Id == "VAC_958");
        Check(me.DeckZone.Count == deck + 1 && me.BoardZone.Count == 0 && ((Minion)shuffled).Health == 4,
            "Deathrattle: shuffled into your deck, keeping its enchantments");
    }

    private static void SharpShipment()
    {
        Stats("WORK_005", 4);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        var held = Core2026Proof.Add(me, "WORK_005");
        Check(!CanPlay(me, held), "no weapon: not playable");
        Play(g, me, WarAxe);
        PlayHeld(g, me, held);
        Check(me.Hero.Weapon.AttackDamage == 5 && me.Hero.Weapon.Durability == 4 && Has(me.Hero.Weapon, "WORK_005e"), "your weapon +2/+2");
        RoundTrip(g, "Sharp Shipment", game =>
        {
            var foe = Summon(game.Player2, Golem);
            var attack = game.Player1.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == foe.Id);
            Check(game.Process(attack) && foe.Damage == 5 && game.Player1.Hero.Weapon.Durability == 3, "the hero attacks for 5; 3 Durability left");
        });
    }

    private static void ImployeeOfTheMonth()
    {
        Stats("WORK_009", 2, 3, 2);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        var imp = (Minion)Core2026Proof.Add(me, "WORK_009");
        Check(CanTarget(me, imp, yeti) && !CanTarget(me, imp, theirs) && !CanTarget(me, imp, me.Hero), "a friendly minion only");
        PlayHeld(g, me, imp, yeti);
        Check(yeti.HasLifeSteal && Has(yeti, "DAL_568e") && !theirs.HasLifeSteal && imp.Card.IsRace(Race.DEMON), "Battlecry: Lifesteal (DAL_568e)");
        me.Hero.Damage = 10;
        RoundTrip(g, "Imployee of the Month", game =>
        {
            End(game); End(game);
            var p = game.Player1;
            Check(game.Process(MinionAttackTask.Any(p, At<Minion>(game, yeti), At<Minion>(game, theirs))) && p.Hero.Damage == 6,
                "Lifesteal heals the damage it deals");
        });
        var none = New(CardClass.WARLOCK); Play(none, none.Player1, "WORK_009");
        Check(none.Player1.BoardZone.Count == 1, "no friendly minion: still playable");
    }

    private static void TravelSecurity()
    {
        Stats("WORK_010", 6, 2, 2);
        Check(Cards.FromId("WORK_010")[GameTag.TAUNT] == 1, "Taunt");
        SummonsRandom((g, me) => Core2026Proof.Kill(g, (Minion)Play(g, me, "WORK_010")), 1, 8, "Travel Security's Deathrattle");
    }

    // ------------------------------------------------------------------------------------------------ The Great Dark Beyond

    private static void EredarBrute()
    {
        Stats("GDB_320", 7, 5, 6);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var brute = Core2026Proof.Add(me, "GDB_320");
        Summon(me, Yeti);
        Check(brute.Cost == 7, "no enemy minion: 7");
        Summon(op, Wisp); Summon(op, Wisp); Summon(op, Wisp);
        Check(brute.Cost == 4, "three enemy minions: 4 (yours do not count)");
        RoundTrip(g, "Eredar Brute (in hand)", game =>
        {
            Core2026Proof.Kill(game, game.Player2.BoardZone.First());
            Check(At<IPlayable>(game, brute).Cost == 5, "one fewer enemy minion: 5");
        });
        PlayHeld(g, me, brute);
        Check(((Minion)brute).HasTaunt && ((Minion)brute).HasLifeSteal && ((Minion)brute).Card.IsRace(Race.DEMON), "Taunt, Lifesteal, a Demon");
    }

    private static void Lightspeed()
    {
        Stats("GDB_457", 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var foe = Summon(op, Golem);
        Play(g, me, "GDB_457", yeti);
        Check(yeti.AttackDamage == 5 && yeti.Health == 7 && yeti.IsRush && Has(yeti, "GDB_457e1"), "a minion +1/+2 and Rush");
        Check(CanAttack(me, yeti, foe) && !CanAttack(me, yeti, op.Hero), "Rush: a minion this turn, not the hero");
        var echo = me.HandZone.SingleOrDefault(c => c.Card.Id == "GDB_457");
        Check(echo != null && echo.IsEcho, "Echo: a copy in your hand");
        PlayHeld(g, me, echo, foe);
        Check(foe.AttackDamage == 8 && foe.Health == 9 && me.HandZone.Count(c => c.Card.Id == "GDB_457") == 1, "the copy plays (any minion), and echoes again");
        RoundTrip(g, "Lightspeed", game =>
        {
            End(game);
            Check(game.Player1.HandZone.All(c => c.Card.Id != "GDB_457") && At<Minion>(game, yeti).Health == 7, "the Echo copy is gone; the buff lasts");
        });
    }

    private static void FirstContact()
    {
        Stats("GDB_864", 1);
        SummonsRandom((g, me) => {
            Play(g, me, "GDB_864");
            Check(me.OverloadOwed == 1, "Overload (1)");
        }, 2, 1, "First Contact");
        var full = New(CardClass.SHAMAN); var p = full.Player1;
        for (int i = 0; i < 7; i++) Summon(p, Wisp);
        Check(!CanPlay(p, Core2026Proof.Add(p, "GDB_864")), "a full board: not playable");
    }

    private static void SpacerockCollector()
    {
        Stats("GDB_875", 1, 2, 1);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var combo = Core2026Proof.Add(me, Eviscerate); var second = Core2026Proof.Add(me, Eviscerate);
        var plain = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Eviscerate);
        Play(g, me, "GDB_875");
        Check(combo.Cost == 1 && second.Cost == 1 && plain.Cost == 4 && theirs.Cost == 2,
            "Battlecry: your next Combo card costs (1) less (every one in hand until one is played; not others, not the opponent's)");
        RoundTrip(g, "Spacerock Collector", game =>
        {
            End(game); End(game);
            var p = game.Player1;
            Check(At<IPlayable>(game, combo).Cost == 1, "it lasts beyond this turn");
            PlayHeld(game, p, At<IPlayable>(game, combo), game.Player2.Hero);
            Check(At<IPlayable>(game, second).Cost == 2 && !p.AppliedEnchantments.Any(e => e.Card.Id == "GDB_875e"), "used by the next Combo card");
        });
        var other = New(CardClass.ROGUE); var q = other.Player1;
        var evis = Core2026Proof.Add(q, Eviscerate);
        Play(other, q, "GDB_875");
        Play(other, q, Moonfire, other.Player2.Hero);
        Check(evis.Cost == 1, "a card without Combo does not use it");
    }

    private static void EscapePod()
    {
        Stats("GDB_877", 3, 2, 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var left = Summon(me, Wisp);
        var pod = (Minion)PlayAt(g, me, "GDB_877", 1);
        var right = Summon(me, Yeti); var far = Summon(me, Golem); var theirs = Summon(op, Yeti);
        Check(pod.IsRush && me.BoardZone.ToList().IndexOf(pod) == 1, "Rush; played between them");
        Core2026Proof.Kill(g, pod);
        Check(left.AttackDamage == 2 && left.Health == 2 && left.IsRush && right.AttackDamage == 5 && right.Health == 6 && right.IsRush
            && Has(right, "GDB_877e") && far.AttackDamage == 7 && !far.IsRush && theirs.AttackDamage == 4,
            "Deathrattle: the minions beside it +1/+1 and Rush (not the others)");
        Check(CanAttack(me, right, theirs) && !CanAttack(me, right, op.Hero), "Rush: a minion this turn, not the hero");
        RoundTrip(g, "Escape Pod", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, right).AttackDamage == 5 && At<Minion>(game, right).IsRush, "lasting");
        });
    }

    private static void DistressSignal()
    {
        Stats("GDB_883", 4);
        SummonsRandom((g, me) => {
            var held = Core2026Proof.Add(me, "GDB_883");
            me.BaseMana = 10; me.UsedMana = 3; me.TemporaryMana = 0;
            var task = me.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id);
            Check(g.Process(task) && me.UsedMana == 5, "refresh 2 Mana Crystals (3 used, 4 paid, 2 refreshed)");
        }, 2, 2, "Distress Signal");
        var low = New(CardClass.PALADIN); var p = low.Player1;
        PlayFree(low, p, Core2026Proof.Add(p, "GDB_883"));
        Check(p.UsedMana == 2, "4 paid, 2 refreshed");
    }

    private static void Infiltrate()
    {
        Stats("GDB_902", 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var chosen = Summon(me, Yeti); var mine = Summon(me, Golem); var a = Summon(op, Golem); var b = Summon(op, Yeti);
        var spell = Core2026Proof.Add(me, "GDB_902");
        Check(!CanTarget(me, spell, op.Hero) && CanTarget(me, spell, a), "a minion, either side");
        PlayHeld(g, me, spell, chosen);
        Check(chosen.Damage == 0 && mine.Damage == 3 && a.Damage == 3 && b.Damage == 3 && op.Hero.Damage == 0 && me.Hero.Damage == 0,
            "3 damage to all other minions (not the chosen one, not heroes)");
        var sd = New(CardClass.DEMONHUNTER); var p = sd.Player1; var drake = Summon(p, AzureDrake); var c = Summon(sd.Player2, Golem);
        Play(sd, p, "GDB_902", c);
        Check(c.Damage == 0 && drake.Damage == 4, "Spell Damage +1: 4");
    }
}
