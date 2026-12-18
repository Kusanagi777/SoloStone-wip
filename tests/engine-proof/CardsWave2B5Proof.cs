using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B5 (CardSets/Standard/Wave2BarrensCardsGen.cs, Wave2StormwindCardsGen.cs): Forged in the Barrens and United in
// Stormwind with their mini-sets, and the hidden Core copies of five of them. Each card is played in a match and its effect checked:
// damage and its targets (with Spell Damage where the card is a spell, and without it where it is not), healing, Lifesteal, Armor,
// stats and keywords, summons by id and slot, draws, costs in hand (both sides), Discover and its pool, random generation across
// seeds, Outcast at the edge and in the middle, Tradeable, deathrattles, triggers on the right side, and for a card with a trigger,
// an aura or a lasting enchantment a clone and snapshot round trip. A hidden Core copy is a reprint row of its original
// (Reprints.ApplyAdded): it plays the original's case under its own id (and CardsWave2Proof.Reprints plays it against the original).
internal static class CardsWave2B5Proof
{
    private static readonly string[] Batch =
    {
        "BAR_026", "BAR_027", "BAR_032", "BAR_045", "BAR_061", "BAR_064", "BAR_065", "BAR_069", "BAR_082", "BAR_309", "BAR_533",
        "BAR_534", "BAR_535", "BAR_537", "BAR_745", "BAR_750", "BAR_844", "BAR_881", "BAR_910", "CORE_BAR_535", "CORE_SW_030",
        "CORE_SW_094", "CORE_SW_107", "CORE_SW_441", "DED_521", "SW_006", "SW_030", "SW_040", "SW_046", "SW_054", "SW_059", "SW_062",
        "SW_063", "SW_067", "SW_071", "SW_086", "SW_090", "SW_093", "SW_094", "SW_107", "SW_314", "SW_315", "SW_321", "SW_412",
        "SW_437", "SW_441", "SW_452", "WC_004", "WC_032", "WC_040",
    };

    [GroupProof("cards-wave2-b5")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B5 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("BAR_026", "GIL_667"), ("BAR_065", "DAL_741"), ("BAR_069", "BOT_448"), ("BAR_745", "EX1_319"),
            ("BAR_750", "OG_083"), ("SW_062", "EX1_105") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B5", Batch, new (string, Action)[]
        {
            ("BAR_026", DeathsHeadCultist), ("BAR_027", DarkspearBerserker), ("BAR_032", PiercingShot), ("BAR_045", AridStormer),
            ("BAR_061", RatchetPrivateer), ("BAR_064", TalentedArcanist), ("BAR_065", VenomousScorpid), ("BAR_069", InjuredMarauder),
            ("BAR_082", BarrensTrapper), ("BAR_309", DesperatePrayer), ("BAR_533", ThorngrowthSentries), ("BAR_534", PridesFury),
            ("BAR_535", () => ThickhideKodo("BAR_535")), ("BAR_537", RazormaneBattleguard), ("BAR_745", HecklefangHyena),
            ("BAR_750", EarthRevenant), ("BAR_844", OutridersAxe), ("BAR_881", InvigoratingSermon), ("BAR_910", GrimoireOfSacrifice),
            ("CORE_BAR_535", () => Copy("CORE_BAR_535", "BAR_535", ThickhideKodo)), ("CORE_SW_030", () => Copy("CORE_SW_030", "SW_030", CargoGuard)),
            ("CORE_SW_094", () => Copy("CORE_SW_094", "SW_094", HeavyPlate)), ("CORE_SW_107", () => Copy("CORE_SW_107", "SW_107", FireSale)),
            ("CORE_SW_441", () => Copy("CORE_SW_441", "SW_441", ShardOfTheNaaru)),
            ("DED_521", MaddestBomber), ("SW_006", StubbornSuspect), ("SW_030", () => CargoGuard("SW_030")), ("SW_040", FelBarrage),
            ("SW_046", CityTax), ("SW_054", StormwindGuard), ("SW_059", DeeprunEngineer), ("SW_062", GoldshireGnoll),
            ("SW_063", BattlegroundBattlemaster), ("SW_067", StockadesGuard), ("SW_071", LionsGuard), ("SW_086", ShadyBartender),
            ("SW_090", TouchOfTheNathrezim), ("SW_093", StormwindFreebooter), ("SW_094", () => HeavyPlate("SW_094")),
            ("SW_107", () => FireSale("SW_107")), ("SW_314", LightbringersHammer), ("SW_315", AllianceBannerman), ("SW_321", AimedShot),
            ("SW_412", Si7Extortion), ("SW_437", Composting), ("SW_441", () => ShardOfTheNaaru("SW_441")), ("SW_452", ChaosLeech),
            ("WC_004", FangboundDruid), ("WC_032", SeedcloudBuckler), ("WC_040", TaintheartTormenter),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword
    private const string Golem = "CS2_186"; // 7/7
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast, cost 2
    private const string Snapjaw = "CS2_119"; // 2/7 Beast, cost 4
    private const string Shieldmasta = "CS2_179"; // 3/5 Taunt, cost 4
    private const string Voidwalker = "CS2_065"; // 1/3 Taunt Demon, cost 1
    private const string MagmaRager = "CS2_118"; // 5/1 Elemental, cost 3
    private const string AzureDrake = "EX1_284"; // 4/5 Dragon (37.0 rebalance; was 4/4), Spell Damage +1, cost 5
    private const string HarvestGolem = "EX1_556"; // 2/3 Deathrattle, cost 3
    private const string DeathsBite = "FP1_021"; // 4/2 weapon with a Deathrattle, cost 4
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // a 4-Cost spell, 6 damage
    private const string Moonfire = "CS2_008"; // a 0-Cost spell, 1 damage

    private static void Check(bool condition, string message) => Wave2Play.Check(condition, message);

    private static void Stats(string id, int cost, int atk = -1, int health = -1)
    {
        var card = Cards.FromId(id);
        int life = card.Type == CardType.WEAPON ? card[GameTag.DURABILITY] : card.Health;
        Check(card.Cost == cost && (atk < 0 || card.ATK == atk) && (health < 0 || life == health),
            id + " is " + cost + (atk < 0 ? "" : " " + atk + "/" + health) + " (its own row)");
    }

    private static bool Has(IEntity entity, string enchantment) =>
        (entity as IPlayable)?.AppliedEnchantments?.Any(e => e.Card.Id == enchantment) == true
        || (entity as Controller)?.AppliedEnchantments?.Any(e => e.Card.Id == enchantment) == true;

    private static bool Dead(Controller player, Minion minion) => !player.BoardZone.Contains(minion);

    private static bool CanAttack(Controller player, IEntity source, ICharacter target) => player.Options().Any(t =>
        (t.PlayerTaskType == PlayerTaskType.MINION_ATTACK || t.PlayerTaskType == PlayerTaskType.HERO_ATTACK) && t.Source?.Id == source.Id
        && t.Target?.Id == target.Id);

    private static bool HeroCanAttack(Controller player, ICharacter target) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);

    private static bool CanPlay(Controller player, IPlayable source) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id);

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target?.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

    // Uses the Hero Power (Steady Shot, which has no target).
    private static void HeroPower(Game game, Controller player)
    {
        player.BaseMana = 10; player.UsedMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target == null);
        Check(task != null && game.Process(task), "hero power accepted");
    }

    // Plays a minion card from hand into a board slot.
    private static Minion PlayAt(Game game, Controller player, string id, int position)
    {
        var source = Core2026Proof.Add(player, id);
        player.BaseMana = 10; player.UsedMana = 0;
        var task = player.Options().OfType<PlayCardTask>().FirstOrDefault(t => t.Source?.Id == source.Id && t.Target == null);
        Check(task != null, "legal play missing: " + id);
        task.ZonePosition = position;
        Check(game.Process(task) && player.BoardZone.ToList().IndexOf((Minion)source) == position, id + " played into slot " + position);
        return (Minion)source;
    }

    private static void Pick(Game game, Controller player, int choice) => Check(game.Process(ChooseTask.Pick(player, choice)), "pick accepted");

    private static Card[] Offered(Game game, Controller player) =>
        player.Choice?.Choices.Select(id => game.IdEntityDic[id].Card).ToArray() ?? Array.Empty<Card>();

    // The damage taken by these characters, together.
    private static int Taken(IEnumerable<ICharacter> characters) => characters.Sum(c => c.Damage);

    // Tradeable: the card in hand can be traded for 1 Mana (it goes into the deck, a card is drawn), and its row says so.
    private static void Tradeable(string id)
    {
        var g = New(); var me = g.Player1;
        var card = Core2026Proof.Add(me, id);
        int deck = me.DeckZone.Count;
        me.BaseMana = 10; me.UsedMana = 0;
        var trade = me.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.TRADE_CARD && t.Source?.Id == card.Id);
        Check(Cards.FromId(id)[GameTag.TRADEABLE] == 1 && trade != null && g.Process(trade), id + " is Tradeable");
        Check(me.UsedMana == 1 && me.HandZone.Count == 1 && !me.HandZone.Contains(card) && me.DeckZone.Count == deck, "traded for 1: into the deck, a card drawn");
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

    // A hidden Core copy: a reprint row of its original with the original's whole behaviour, and the original's case played as it.
    private static void Copy(string id, string originalId, Action<string> play)
    {
        Card card = Cards.FromId(id), original = Cards.FromId(originalId);
        Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId
            && ReferenceEquals(card.Power, original.Power) && card.Identity == original.Identity && card.Name == original.Name
            && card.Cost == original.Cost && card.ATK == original.ATK && card.Health == original.Health
            && card[GameTag.DURABILITY] == original[GameTag.DURABILITY] && card[GameTag.TRADEABLE] == original[GameTag.TRADEABLE],
            id + " reprints " + originalId + " (same card, same numbers)");
        play(id);
    }

    // A random card a task made: never a wave card (they are in no pool).
    private static bool Pooled(Card card) => card != null && !AddedCards.Contains(card.Id) && !AddedCards.Wave2Support.Contains(card.Id);

    // ------------------------------------------------------------------------------------------------ Forged in the Barrens

    private static void DeathsHeadCultist()
    {
        Stats("BAR_026", 3, 2, 4);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10; op.Hero.Damage = 10;
        var cultist = (Minion)Play(g, me, "BAR_026");
        Check(cultist.HasTaunt && cultist.Card.IsRace(Race.QUILBOAR) && me.Hero.Damage == 10, "a Quilboar with Taunt; nothing on play");
        RoundTrip(g, "Death's Head Cultist", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, cultist));
            Check(game.Player1.Hero.Damage == 6 && game.Player2.Hero.Damage == 10, "Deathrattle: restore 4 Health to your hero, not the enemy's");
        });
    }

    private static void DarkspearBerserker()
    {
        Stats("BAR_027", 4, 5, 7);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var berserker = (Minion)Play(g, me, "BAR_027");
        Check(me.Hero.Health == 30, "nothing on play");
        RoundTrip(g, "Darkspear Berserker", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, berserker));
            Check(game.Player1.Hero.Health == 25 && game.Player2.Hero.Health == 30, "Deathrattle: 5 damage to your hero (no spell damage), not the enemy's");
        });
    }

    private static void PiercingShot()
    {
        Stats("BAR_032", 4);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti); var golem = Summon(op, Golem); var mine = Summon(me, Yeti);
        var shot = Core2026Proof.Add(me, "BAR_032");
        Check(CanTarget(me, shot, yeti) && CanTarget(me, shot, mine) && !CanTarget(me, shot, op.Hero) && !CanTarget(me, shot, me.Hero), "a minion");
        PlayHeld(g, me, shot, yeti);
        Check(Dead(op, yeti) && op.Hero.Health == 29 && me.Hero.Health == 30, "6 damage to a 5-Health minion: the excess 1 hits the enemy hero");
        Play(g, me, "BAR_032", golem);
        Check(golem.Health == 1 && op.Hero.Health == 29, "no excess: the hero is not hit");
        Play(g, me, "BAR_032", mine);
        Check(Dead(me, mine) && op.Hero.Health == 28 && me.Hero.Health == 30, "a friendly minion: the excess still hits the enemy hero");
        var boosted = New(CardClass.HUNTER); var target = Summon(boosted.Player2, Yeti); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "BAR_032", target);
        Check(boosted.Player2.Hero.Health == 28, "spell damage: 7 damage, an excess of 2 (the excess itself not raised again)");
    }

    private static void AridStormer()
    {
        Stats("BAR_045", 3, 2, 5);
        var cold = New(CardClass.SHAMAN); var foe = Summon(cold.Player2, Yeti);
        var plain = (Minion)Play(cold, cold.Player1, "BAR_045");
        Check(!plain.IsRush && !plain.HasWindfury && !Has(plain, "BAR_045e") && !CanAttack(cold.Player1, plain, foe), "no Elemental last turn: nothing");
        var now = New(CardClass.SHAMAN);
        Play(now, now.Player1, MagmaRager);
        var same = (Minion)Play(now, now.Player1, "BAR_045");
        Check(!same.IsRush && !same.HasWindfury, "an Elemental this turn is not last turn");
        var theirs = New(CardClass.SHAMAN);
        End(theirs); Play(theirs, theirs.Player2, MagmaRager); End(theirs);
        var notMine = (Minion)Play(theirs, theirs.Player1, "BAR_045");
        Check(!notMine.IsRush && !notMine.HasWindfury, "the opponent's Elemental does not count");
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        Play(g, me, MagmaRager);
        End(g); End(g);
        var a = Summon(op, Wisp); var b = Summon(op, Wisp);
        var stormer = (Minion)Play(g, me, "BAR_045");
        Check(stormer.IsRush && stormer.HasWindfury && Has(stormer, "BAR_045e"), "an Elemental last turn: Rush and Windfury");
        Check(CanAttack(me, stormer, a) && !CanAttack(me, stormer, op.Hero), "Rush: a minion on the turn it is played");
        RoundTrip(g, "Arid Stormer", game =>
        {
            var s = At<Minion>(game, stormer);
            Core2026Proof.Attack(game, s, At<Minion>(game, a));
            Check(CanAttack(game.Player1, s, At<Minion>(game, b)), "Windfury: a second attack");
            Core2026Proof.Attack(game, s, At<Minion>(game, b));
            Check(Dead(game.Player2, At<Minion>(game, a)) && Dead(game.Player2, At<Minion>(game, b)) && s.Damage == 2, "both attacks were made");
            Check(!CanAttack(game.Player1, s, game.Player2.Hero), "no third");
        });
    }

    private static void RatchetPrivateer()
    {
        Stats("BAR_061", 3, 4, 3);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        End(g); Play(g, op, WarAxe); End(g);
        Play(g, me, WarAxe);
        var privateer = (Minion)Play(g, me, "BAR_061");
        Check(me.Hero.Weapon.AttackDamage == 4 && Has(me.Hero.Weapon, "BAR_061e") && me.Hero.AttackDamage == 4, "your weapon gets +1 Attack");
        Check(op.Hero.Weapon.AttackDamage == 3 && !Has(op.Hero.Weapon, "BAR_061e") && privateer.AttackDamage == 4, "not the opponent's weapon, not itself");
        var none = New(CardClass.ROGUE);
        var alone = (Minion)Play(none, none.Player1, "BAR_061");
        Check(none.Player1.Hero.Weapon == null && alone.AttackDamage == 4, "no weapon: nothing");
    }

    private static void TalentedArcanist()
    {
        Stats("BAR_064", 2, 1, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        Play(g, me, "BAR_064");
        Check(me.CurrentSpellPower == 2 && op.CurrentSpellPower == 0 && Has(me, "BAR_064e"), "Spell Damage +2 for you, not the opponent");
        RoundTrip(g, "Talented Arcanist", game =>
        {
            var p = game.Player1; var o = game.Player2;
            Play(game, p, Yeti);
            Check(p.CurrentSpellPower == 2, "a minion does not use it up");
            Play(game, p, Moonfire, At<Minion>(game, golem));
            Check(At<Minion>(game, golem).Health == 4 && p.CurrentSpellPower == 0 && !Has(p, "BAR_064e"), "the next spell deals 1 + 2; then it is gone");
            Play(game, p, Moonfire, At<Minion>(game, golem));
            Check(At<Minion>(game, golem).Health == 3, "the spell after it deals 1");
        });
        var unused = New(CardClass.MAGE);
        Play(unused, unused.Player1, "BAR_064");
        End(unused);
        Check(unused.Player1.CurrentSpellPower == 0 && !Has(unused.Player1, "BAR_064e"), "this turn only");
    }

    private static void VenomousScorpid()
    {
        Stats("BAR_065", 3, 1, 3);
        for (int seed = 1; seed <= 5; seed++)
        {
            var g = New(CardClass.PRIEST, seed); var me = g.Player1; var op = g.Player2;
            var scorpid = (Minion)Play(g, me, "BAR_065");
            Check(scorpid.Poisonous && scorpid.Card.IsRace(Race.BEAST), "a Beast with Poisonous");
            var offered = Offered(g, me);
            Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL && (c.Class == CardClass.PRIEST || c.Class == CardClass.NEUTRAL))
                && offered.All(Pooled) && offered.Select(c => c.Id).Distinct().Count() == 3, "Discover: three spells");
            string picked = offered[2].Id;
            Pick(g, me, me.Choice.Choices[2]);
            Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == picked, "the picked spell is in hand");
            if (seed > 1) continue;
            var golem = Summon(op, Golem);
            Core2026Proof.Attack(g, scorpid, golem);
            Check(Dead(op, golem), "Poisonous kills a 7/7");
        }
    }

    private static void InjuredMarauder()
    {
        Stats("BAR_069", 4, 5, 10);
        var g = New(); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var marauder = (Minion)Play(g, me, "BAR_069");
        Check(marauder.HasTaunt && marauder.Health == 4 && marauder.Damage == 6, "Taunt; 6 damage to itself (no spell damage)");
        Check(me.Hero.Damage == 0 && op.Hero.Damage == 0, "no hero is hit");
    }

    private static void BarrensTrapper()
    {
        Stats("BAR_082", 3, 2, 4);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var harvest = Core2026Proof.Add(me, HarvestGolem); var bite = Core2026Proof.Add(me, DeathsBite);
        var yeti = Core2026Proof.Add(me, Yeti); var fireball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, HarvestGolem);
        var trapper = (Minion)Play(g, me, "BAR_082");
        Check(harvest.Cost == 2 && bite.Cost == 3, "your Deathrattle cards (a minion and a weapon) cost (1) less");
        Check(yeti.Cost == 4 && fireball.Cost == 4 && theirs.Cost == 3, "other cards and the opponent's Deathrattle card do not");
        RoundTrip(g, "Barrens Trapper", game =>
        {
            var p = game.Player1;
            var later = Core2026Proof.Add(p, HarvestGolem);
            game.DeathProcessingAndAuraUpdate();
            Check(later.Cost == 2, "a Deathrattle card drawn later too");
            Core2026Proof.Kill(game, At<Minion>(game, trapper));
            Check(later.Cost == 3 && At<IPlayable>(game, bite).Cost == 4, "gone with it");
        });
    }

    private static void DesperatePrayer()
    {
        Stats("BAR_309", 0);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10; op.Hero.Damage = 10;
        var mine = Summon(me, Yeti); mine.Damage = 3;
        Play(g, me, "BAR_309");
        Check(me.Hero.Damage == 5 && op.Hero.Damage == 5, "restore 5 Health to each hero");
        Check(mine.Damage == 3, "no minion is healed");
        var full = New(CardClass.PRIEST); full.Player1.Hero.Damage = 2;
        Play(full, full.Player1, "BAR_309");
        Check(full.Player1.Hero.Damage == 0 && full.Player2.Hero.Health == 30, "never above full");
    }

    private static void ThorngrowthSentries()
    {
        Stats("BAR_533", 2);
        Stats("BAR_533t", 1, 1, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        Play(g, me, "BAR_533");
        var turtles = me.BoardZone.ToArray();
        Check(turtles.Length == 2 && turtles.All(m => m.Card.Id == "BAR_533t" && m.HasTaunt && m.Card.IsRace(Race.BEAST)
            && m.AttackDamage == 1 && m.Health == 2) && op.BoardZone.Count == 0, "two 1/2 Taunt Turtles for you");
        var crowded = New(CardClass.DRUID);
        for (int i = 0; i < 6; i++) Summon(crowded.Player1, Wisp);
        Play(crowded, crowded.Player1, "BAR_533");
        Check(crowded.Player1.BoardZone.Count == 7 && crowded.Player1.BoardZone.Count(m => m.Card.Id == "BAR_533t") == 1, "one slot: one Turtle");
        var full = New(CardClass.DRUID);
        for (int i = 0; i < 7; i++) Summon(full.Player1, Wisp);
        Check(!CanPlay(full.Player1, Core2026Proof.Add(full.Player1, "BAR_533")), "a full board: not playable");
    }

    private static void PridesFury()
    {
        Stats("BAR_534", 4);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Wisp); var theirs = Summon(op, Yeti);
        Summon(me, AzureDrake);
        Play(g, me, "BAR_534");
        Check(a.AttackDamage == 5 && a.Health == 8 && b.AttackDamage == 2 && b.Health == 4 && Has(a, "BAR_534e"), "your minions get +1/+3");
        Check(theirs.AttackDamage == 4 && theirs.Health == 5 && me.Hero.AttackDamage == 0, "not the enemy's, not your hero");
    }

    private static void ThickhideKodo(string id)
    {
        Stats(id, 4, 3, 5);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var kodo = (Minion)Play(g, me, id);
        Check(kodo.HasTaunt && kodo.Card.IsRace(Race.BEAST) && me.Hero.Armor == 0, "a Beast with Taunt; nothing on play");
        RoundTrip(g, id, game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, kodo));
            Check(game.Player1.Hero.Armor == 5 && game.Player2.Hero.Armor == 0, "Deathrattle: you gain 5 Armor, the opponent nothing");
        });
    }

    private static void RazormaneBattleguard()
    {
        Stats("BAR_537", 2, 2, 3);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var first = Core2026Proof.Add(me, Shieldmasta); var second = Core2026Proof.Add(me, Shieldmasta);
        var yeti = Core2026Proof.Add(me, Yeti); var fireball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Shieldmasta);
        Play(g, me, "BAR_537");
        Check(first.Cost == 2 && second.Cost == 2, "your Taunt minions cost (2) less");
        Check(yeti.Cost == 4 && fireball.Cost == 4 && theirs.Cost == 4, "not other cards, not the opponent's Taunt minion");
        Play(g, me, "BAR_533");
        Check(first.Cost == 2, "summoned Taunt minions are not played");
        RoundTrip(g, "Razormane Battleguard", game =>
        {
            var p = game.Player1; var o = game.Player2;
            PlayHeld(game, p, At<IPlayable>(game, first));
            Check(p.UsedMana == 2 && At<IPlayable>(game, second).Cost == 4, "the first one is played for 2; the next one costs 4 this turn");
            End(game);
            Check(At<IPlayable>(game, second).Cost == 2, "a new turn (the opponent's): 2 again");
            PlayHeld(game, o, At<IPlayable>(game, theirs));
            Check(At<IPlayable>(game, second).Cost == 2, "the opponent's Taunt minion does not count");
            End(game);
            Check(At<IPlayable>(game, second).Cost == 2, "your next turn: 2");
        });
        var before = New(CardClass.DRUID); var p1 = before.Player1;
        Play(before, p1, Voidwalker);
        var held = Core2026Proof.Add(p1, Shieldmasta);
        Play(before, p1, "BAR_537");
        Check(held.Cost == 4, "a Taunt minion played before it this turn was the first");
    }

    private static void HecklefangHyena()
    {
        Stats("BAR_745", 2, 2, 4);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var hyena = (Minion)Play(g, me, "BAR_745");
        Check(hyena.Card.IsRace(Race.BEAST) && me.Hero.Health == 27 && op.Hero.Health == 30, "a Beast; 3 damage to your hero");
    }

    private static void EarthRevenant()
    {
        Stats("BAR_750", 4, 2, 6);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Yeti); var b = Summon(op, Wisp); var mine = Summon(me, Yeti);
        Summon(me, AzureDrake);
        var revenant = (Minion)Play(g, me, "BAR_750");
        Check(revenant.HasTaunt && revenant.Card.IsRace(Race.ELEMENTAL), "an Elemental with Taunt");
        Check(a.Damage == 1 && Dead(op, b) && mine.Damage == 0 && revenant.Damage == 0, "1 damage to the enemy minions (no spell damage), not yours");
        Check(op.Hero.Damage == 0 && me.Hero.Damage == 0, "no hero");
    }

    private static void OutridersAxe()
    {
        Stats("BAR_844", 4, 3, 3);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var wisp = Summon(op, Wisp); var golem = Summon(op, Golem);
        Play(g, me, "BAR_844");
        var mine = Summon(me, Golem);
        int hand = me.HandZone.Count, deck = me.DeckZone.Count;
        Core2026Proof.Attack(g, mine, wisp);
        Check(me.HandZone.Count == hand, "a minion's kill draws nothing");
        var other = Summon(op, Wisp);
        RoundTrip(g, "Outrider's Axe", game =>
        {
            var p = game.Player1;
            HeroAttack(game, p, At<Minion>(game, other));
            Check(p.HandZone.Count == hand + 1 && p.DeckZone.Count == deck - 1, "your hero attacks and kills a minion: draw a card");
            End(game); End(game);
            int before = p.HandZone.Count;
            HeroAttack(game, p, At<Minion>(game, golem));
            Check(p.HandZone.Count == before && !Dead(game.Player2, At<Minion>(game, golem)), "a minion that survives: nothing");
        });
        var face = New(CardClass.WARRIOR);
        Play(face, face.Player1, "BAR_844");
        int faceHand = face.Player1.HandZone.Count;
        HeroAttack(face, face.Player1, face.Player2.Hero);
        Check(face.Player1.HandZone.Count == faceHand, "attacking the hero: nothing");
        // The opponent's hero attacking and killing your minion on its turn is not your hero's attack.
        var theirs = New(CardClass.WARRIOR); var p1 = theirs.Player1; var p2 = theirs.Player2;
        Play(theirs, p1, "BAR_844");
        var victim = Summon(p1, Wisp);
        End(theirs);
        Play(theirs, p2, WarAxe);
        int p1Hand = p1.HandZone.Count, p2Hand = p2.HandZone.Count;
        HeroAttack(theirs, p2, victim);
        Check(Dead(p1, victim) && p1.HandZone.Count == p1Hand && p2.HandZone.Count == p2Hand, "the opponent's hero attack draws for nobody");
    }

    private static void InvigoratingSermon()
    {
        Stats("BAR_881", 4);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var inHand = Core2026Proof.Add(me, Yeti); var spell = Core2026Proof.Add(me, Fireball);
        var onBoard = Summon(me, Yeti); var theirs = Summon(op, Yeti); var theirHand = Core2026Proof.Add(op, Yeti);
        Play(g, me, "BAR_881");
        Check(((Minion)inHand).AttackDamage == 5 && ((Minion)inHand).Health == 6 && Has(inHand, "BAR_881e"), "the minion in your hand gets +1/+1");
        Check(onBoard.AttackDamage == 5 && onBoard.Health == 6, "the minion on your board too");
        Check(me.DeckZone.Count > 0 && me.DeckZone.All(p => Has(p, "BAR_881e") && ((Minion)p).AttackDamage == 5 && ((Minion)p).Health == 6),
            "every minion in your deck too");
        Check(!Has(spell, "BAR_881e"), "not a spell");
        Check(theirs.AttackDamage == 4 && !Has(theirHand, "BAR_881e") && op.DeckZone.All(p => !Has(p, "BAR_881e")), "nothing of the opponent's");
        var drawn = Generic.Draw(me);
        Check(drawn is Minion m && m.AttackDamage == 5 && m.Health == 6, "a deck minion drawn later keeps it");
    }

    private static void GrimoireOfSacrifice()
    {
        Stats("BAR_910", 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var victim = Summon(me, Yeti); var kept = Summon(me, Yeti);
        var a = Summon(op, Yeti); var b = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, "BAR_910");
        Check(CanTarget(me, spell, victim) && !CanTarget(me, spell, a) && !CanTarget(me, spell, me.Hero) && !CanTarget(me, spell, op.Hero),
            "a friendly minion");
        PlayHeld(g, me, spell, victim);
        Check(Dead(me, victim) && kept.Damage == 0, "destroys it; your other minion is untouched");
        Check(a.Damage == 2 && b.Damage == 2 && op.Hero.Damage == 0, "2 damage to all enemy minions, not the hero");
        var boosted = New(CardClass.WARLOCK); var drake = Summon(boosted.Player1, AzureDrake); var other = Summon(boosted.Player1, Yeti);
        var foe = Summon(boosted.Player2, Golem);
        Play(boosted, boosted.Player1, "BAR_910", other);
        Check(foe.Damage == 3 && drake.Damage == 0, "spell damage: 3");
        var none = New(CardClass.WARLOCK);
        Check(!CanPlay(none.Player1, Core2026Proof.Add(none.Player1, "BAR_910")), "no friendly minion: not playable");
    }

    private static void FangboundDruid()
    {
        Stats("WC_004", 3, 4, 3);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var beast = Core2026Proof.Add(me, Snapjaw); var yeti = Core2026Proof.Add(me, Yeti); var theirs = Core2026Proof.Add(op, Snapjaw);
        var druid = (Minion)Play(g, me, "WC_004");
        Check(druid.HasTaunt && beast.Cost == 4, "Taunt; nothing on play");
        RoundTrip(g, "Fangbound Druid", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, druid));
            Check(At<IPlayable>(game, beast).Cost == 2 && Has(At<IPlayable>(game, beast), "WC_004t"), "Deathrattle: the Beast in your hand costs (2) less");
            Check(At<IPlayable>(game, yeti).Cost == 4 && At<IPlayable>(game, theirs).Cost == 4, "not a non-Beast, not the opponent's Beast");
        });
        var seen = new HashSet<int>();
        for (int seed = 1; seed <= 10; seed++)
        {
            var r = New(CardClass.DRUID, seed); var x = Core2026Proof.Add(r.Player1, Snapjaw); var y = Core2026Proof.Add(r.Player1, Snapjaw);
            var others = new[] { Core2026Proof.Add(r.Player1, Yeti), Core2026Proof.Add(r.Player1, Yeti), Core2026Proof.Add(r.Player1, Fireball) };
            var d = (Minion)Play(r, r.Player1, "WC_004");
            Core2026Proof.Kill(r, d);
            var cheap = new[] { x, y }.Where(p => p.Cost == 2).ToArray();
            Check(cheap.Length == 1 && others.All(p => p.Cost == 4 && !Has(p, "WC_004t")), "one Beast, never another card");
            seen.Add(cheap[0].Id);
        }
        Check(seen.Count == 2, "a random one");
    }

    private static void SeedcloudBuckler()
    {
        Stats("WC_032", 3, 2, 3);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Wisp); var theirs = Summon(op, Yeti);
        Play(g, me, "WC_032");
        Check(me.Hero.Weapon?.Card.Id == "WC_032" && !a.HasDivineShield, "equipped; nothing yet");
        RoundTrip(g, "Seedcloud Buckler", game =>
        {
            var p = game.Player1;
            p.Hero.Weapon.ToBeDestroyed = true;
            game.DeathProcessingAndAuraUpdate();
            Check(p.Hero.Weapon == null && At<Minion>(game, a).HasDivineShield && At<Minion>(game, b).HasDivineShield,
                "Deathrattle: your minions get Divine Shield");
            Check(!At<Minion>(game, theirs).HasDivineShield, "not the enemy's");
        });
    }

    private static void TaintheartTormenter()
    {
        Stats("WC_040", 8, 8, 8);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var theirSpell = Core2026Proof.Add(op, Fireball); var theirMinion = Core2026Proof.Add(op, Yeti); var mine = Core2026Proof.Add(me, Fireball);
        var tormenter = (Minion)Play(g, me, "WC_040");
        Check(tormenter.HasTaunt && tormenter.Card.IsRace(Race.DEMON), "a Demon with Taunt");
        Check(theirSpell.Cost == 6 && theirMinion.Cost == 4 && mine.Cost == 4, "your opponent's spells cost (2) more; not its minions, not your spells");
        RoundTrip(g, "Taintheart Tormenter", game =>
        {
            var later = Core2026Proof.Add(game.Player2, Fireball);
            game.DeathProcessingAndAuraUpdate();
            Check(later.Cost == 6, "a spell they draw later too");
            Core2026Proof.Kill(game, At<Minion>(game, tormenter));
            Check(later.Cost == 4 && At<IPlayable>(game, theirSpell).Cost == 4, "gone with it");
        });
    }

    // ------------------------------------------------------------------------------------------------ United in Stormwind

    private static void MaddestBomber()
    {
        Stats("DED_521", 8, 9, 8);
        var friendlyHit = false; var spread = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1; var op = g.Player2;
            var drake = Summon(me, AzureDrake); var golem = Summon(op, Golem);
            var bomber = (Minion)Play(g, me, "DED_521");
            var others = new ICharacter[] { me.Hero, op.Hero, drake, golem };
            Check(Taken(others) == 12, "12 damage split among the other characters (no spell damage from Azure Drake)");
            Check(bomber.Damage == 0, "never itself");
            friendlyHit |= me.Hero.Damage > 0 || drake.Damage > 0;
            spread.Add(op.Hero.Damage);
        }
        Check(friendlyHit && spread.Count > 1, "random, and friendly characters can be hit");
    }

    private static void StubbornSuspect()
    {
        Stats("SW_006", 4, 3, 3);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1; var op = g.Player2;
            var left = Summon(me, Yeti); var right = Summon(me, Yeti); var suspect = PlayAt(g, me, "SW_006", 1);
            if (seed == 1)
                RoundTrip(g, "Stubborn Suspect", game => Core2026Proof.Kill(game, At<Minion>(game, suspect)));
            else
                Core2026Proof.Kill(g, suspect);
            var board = me.BoardZone.ToArray();
            Check(board.Length == 3 && board[0] == left && board[2] == right, "Deathrattle: a minion in its place");
            var summoned = board[1].Card;
            Check(summoned.Cost == 3 && summoned.Type == CardType.MINION && Pooled(summoned) && op.BoardZone.Count == 0,
                "a random 3-Cost minion for you, never a wave card");
            seen.Add(summoned.Id);
        }
        Check(seen.Count > 3, "random");
    }

    private static void CargoGuard(string id)
    {
        Stats(id, 3, 2, 4);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var guard = (Minion)Play(g, me, id);
        Check(guard.Card.IsRace(Race.PIRATE) && me.Hero.Armor == 0, "a Pirate; nothing on play");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1; var o = game.Player2;
            End(game);
            Check(p.Hero.Armor == 3 && o.Hero.Armor == 0, "at the end of your turn, you gain 3 Armor");
            End(game);
            Check(p.Hero.Armor == 3, "not at the end of the opponent's turn");
            End(game);
            Check(p.Hero.Armor == 6, "each of your turns");
        });
    }

    private static void FelBarrage()
    {
        Stats("SW_040", 2);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var croc = Summon(op, Crocolisk); var yeti = Summon(op, Yeti); var mine = Summon(me, Wisp);
        Play(g, me, "SW_040");
        Check(Dead(op, croc) && yeti.Damage == 0 && op.Hero.Damage == 0, "2 damage to the lowest Health enemy, twice: the 3-Health minion dies");
        Check(!Dead(me, mine) && me.Hero.Damage == 0, "never a friendly character, though lower");
        var boosted = New(CardClass.DEMONHUNTER); var b2 = boosted.Player2;
        var c2 = Summon(b2, Crocolisk); var y2 = Summon(b2, Yeti); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SW_040");
        Check(Dead(b2, c2) && y2.Damage == 3 && b2.Hero.Damage == 0, "spell damage: 3 each; the second hit finds the new lowest");
        var face = New(CardClass.DEMONHUNTER);
        Play(face, face.Player1, "SW_040");
        Check(face.Player2.Hero.Damage == 4, "no enemy minion: the hero twice");
        var tied = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var r = New(CardClass.DEMONHUNTER, seed); var x = Summon(r.Player2, Golem); var y = Summon(r.Player2, Golem);
            Summon(r.Player2, Wisp);
            Play(r, r.Player1, "SW_040");
            Check(x.Damage + y.Damage == 2 && r.Player2.Hero.Damage == 0, "the Wisp dies on the first hit; the second hits a lowest");
            tied.Add(x.Damage);
        }
        Check(tied.Count == 2, "a tie is broken at random");
    }

    private static void CityTax()
    {
        Stats("SW_046", 2);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10;
        var enemies = new[] { Summon(op, Yeti), Summon(op, Yeti), Summon(op, Yeti) }; var mine = Summon(me, Yeti);
        Play(g, me, "SW_046");
        Check(enemies.All(m => m.Damage == 1) && mine.Damage == 0 && op.Hero.Damage == 0, "1 damage to all enemy minions");
        Check(me.Hero.Damage == 7, "Lifesteal: you heal 3");
        var boosted = New(CardClass.PRIEST); boosted.Player1.Hero.Damage = 10;
        var foes = new[] { Summon(boosted.Player2, Yeti), Summon(boosted.Player2, Yeti) }; Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SW_046");
        Check(foes.All(m => m.Damage == 2) && boosted.Player1.Hero.Damage == 6, "spell damage: 2 each, and the heal follows (4)");
        Tradeable("SW_046");
    }

    private static void StormwindGuard()
    {
        Stats("SW_054", 5, 4, 5);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Yeti); var c = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var guard = PlayAt(g, me, "SW_054", 1);
        Check(guard.HasTaunt && guard.AttackDamage == 4 && guard.Health == 5, "Taunt, and no buff on itself");
        Check(new[] { a, b }.All(m => m.AttackDamage == 5 && m.Health == 6 && Has(m, "SW_054e") && !m.HasTaunt),
            "the minions next to it get +1/+1 (no Taunt, as EX1_093e has)");
        Check(c.AttackDamage == 4 && c.Health == 5 && enemy.AttackDamage == 4 && enemy.Health == 5, "the far one and the enemy's do not");
    }

    private static void DeeprunEngineer()
    {
        Stats("SW_059", 2, 1, 2);
        for (int seed = 1; seed <= 6; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1;
            Play(g, me, "SW_059");
            var offered = Offered(g, me);
            Check(offered.Length == 3 && offered.All(c => c.Type == CardType.MINION && c.IsRace(Race.MECHANICAL)
                && (c.Class == CardClass.WARRIOR || c.Class == CardClass.NEUTRAL)) && offered.All(Pooled), "Discover: three Mechs");
            void Picked(Game game)
            {
                var p = game.Player1;
                string picked = Offered(game, p)[1].Id;
                Pick(game, p, p.Choice.Choices[1]);
                var hand = p.HandZone.Single();
                Check(hand.Card.Id == picked && Has(hand, "SW_059e") && hand.Cost == Math.Max(0, hand.Card.Cost - 1), "the picked Mech costs (1) less");
                var other = Core2026Proof.Add(p, Yeti);
                Check(other.Cost == 4, "only the picked card");
            }
            if (seed == 1) RoundTrip(g, "Deeprun Engineer", Picked); else Picked(g);
        }
    }

    private static void GoldshireGnoll()
    {
        Stats("SW_062", 10, 5, 4);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var gnoll = Core2026Proof.Add(me, "SW_062");
        g.DeathProcessingAndAuraUpdate();
        Check(gnoll.Cost == 10, "alone in hand: 10");
        for (int i = 0; i < 4; i++) Core2026Proof.Add(me, Yeti);
        var theirs = Core2026Proof.Add(op, "SW_062");
        g.DeathProcessingAndAuraUpdate();
        Check(gnoll.Cost == 6 && theirs.Cost == 10, "(1) less for each other card in your hand");
        var enemy = Summon(op, Yeti);
        PlayHeld(g, me, gnoll);
        Check(me.UsedMana == 6 && ((Minion)gnoll).IsRush && CanAttack(me, gnoll, enemy) && !CanAttack(me, gnoll, op.Hero), "played for 6; Rush");
    }

    private static void BattlegroundBattlemaster()
    {
        Stats("SW_063", 6, 5, 5);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Yeti); var c = Summon(me, Yeti); var enemy = Summon(op, Wisp); var theirs = Summon(op, Yeti);
        var master = PlayAt(g, me, "SW_063", 1);
        Check(a.HasWindfury && b.HasWindfury && Has(a, "SW_063e"), "adjacent minions have Windfury");
        Check(!c.HasWindfury && !master.HasWindfury && !theirs.HasWindfury, "not the far one, not itself, not the enemy's");
        RoundTrip(g, "Battleground Battlemaster", game =>
        {
            var p = game.Player1;
            var left = At<Minion>(game, a);
            Core2026Proof.Attack(game, left, At<Minion>(game, enemy));
            Check(CanAttack(p, left, game.Player2.Hero), "Windfury: a second attack");
            Core2026Proof.Kill(game, At<Minion>(game, master));
            Check(!left.HasWindfury && !At<Minion>(game, b).HasWindfury, "gone with it");
        });
    }

    private static void StockadesGuard()
    {
        Stats("SW_067", 1, 1, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var guard = Core2026Proof.Add(me, "SW_067");
        Check(CanTarget(me, guard, mine) && !CanTarget(me, guard, enemy) && !CanTarget(me, guard, me.Hero), "a friendly minion");
        PlayHeld(g, me, guard, mine);
        Check(mine.HasTaunt && Has(mine, "AT_069e") && !((Minion)guard).HasTaunt && !enemy.HasTaunt, "it gets Taunt");
        var empty = New();
        Play(empty, empty.Player1, "SW_067");
        Check(empty.Player1.BoardZone.Count == 1, "no friendly minion: played without a target");
    }

    private static void LionsGuard()
    {
        Stats("SW_071", 5, 4, 6);
        foreach (var (mine, theirs, buffed) in new[] { (15, 30, true), (14, 30, true), (16, 30, false), (30, 15, false), (30, 30, false) })
        {
            var g = New(); var me = g.Player1; var op = g.Player2;
            me.Hero.Damage = 30 - mine; op.Hero.Damage = 30 - theirs;
            var guard = (Minion)Play(g, me, "SW_071");
            bool got = guard.AttackDamage == 6 && guard.Health == 10 && guard.HasTaunt && Has(guard, "SW_071e");
            bool plain = guard.AttackDamage == 4 && guard.Health == 6 && !guard.HasTaunt && !Has(guard, "SW_071e");
            Check(buffed ? got : plain, $"your hero at {me.Hero.Health}, the enemy at {op.Hero.Health}: " + (buffed ? "+2/+4 and Taunt" : "nothing"));
        }
    }

    private static void ShadyBartender()
    {
        Stats("SW_086", 5, 4, 4);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var demon = Summon(me, Voidwalker); var yeti = Summon(me, Yeti); var theirs = Summon(op, Voidwalker);
        var heldDemon = Core2026Proof.Add(me, Voidwalker);
        var bartender = (Minion)Play(g, me, "SW_086");
        Check(demon.AttackDamage == 3 && demon.Health == 5 && Has(demon, "SW_086e"), "your Demon gets +2/+2");
        Check(yeti.AttackDamage == 4 && theirs.AttackDamage == 1 && bartender.AttackDamage == 4 && !Has(heldDemon, "SW_086e"),
            "not a non-Demon, not the enemy's Demon, not itself, not a Demon in hand");
        Tradeable("SW_086");
    }

    private static void TouchOfTheNathrezim()
    {
        Stats("SW_090", 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10; op.Hero.Damage = 10;
        var wisp = Summon(op, Wisp); var yeti = Summon(op, Yeti);
        var touch = Core2026Proof.Add(me, "SW_090");
        Check(CanTarget(me, touch, yeti) && !CanTarget(me, touch, op.Hero) && !CanTarget(me, touch, me.Hero), "a minion");
        PlayHeld(g, me, touch, yeti);
        Check(yeti.Damage == 2 && me.Hero.Damage == 10, "2 damage; it survives: no heal");
        Play(g, me, "SW_090", wisp);
        Check(Dead(op, wisp) && me.Hero.Damage == 7 && op.Hero.Damage == 10, "it dies: restore 3 Health to your hero, not the enemy's");
        var boosted = New(CardClass.WARLOCK); boosted.Player1.Hero.Damage = 10;
        var croc = Summon(boosted.Player2, Crocolisk); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SW_090", croc);
        Check(Dead(boosted.Player2, croc) && boosted.Player1.Hero.Damage == 7, "spell damage: 3 kills a 3-Health minion, and it heals");
    }

    private static void StormwindFreebooter()
    {
        Stats("SW_093", 3, 3, 4);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var freebooter = (Minion)Play(g, me, "SW_093");
        Check(freebooter.Card.IsRace(Race.PIRATE) && me.Hero.AttackDamage == 2 && Has(me.Hero, "SW_093e") && op.Hero.AttackDamage == 0,
            "a Pirate; your hero has +2 Attack");
        RoundTrip(g, "Stormwind Freebooter", game =>
        {
            var p = game.Player1;
            HeroAttack(game, p, game.Player2.Hero);
            Check(game.Player2.Hero.Damage == 2, "the hero attacks for 2");
            End(game);
            Check(p.Hero.AttackDamage == 0 && !Has(p.Hero, "SW_093e"), "this turn only");
        });
        var armed = New(CardClass.ROGUE);
        Play(armed, armed.Player1, WarAxe);
        Play(armed, armed.Player1, "SW_093");
        Check(armed.Player1.Hero.AttackDamage == 5, "with a weapon: 3 + 2");
    }

    private static void HeavyPlate(string id)
    {
        Stats(id, 3);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        Play(g, me, id);
        Check(me.Hero.Armor == 8 && op.Hero.Armor == 0, "you gain 8 Armor");
        Tradeable(id);
    }

    private static void FireSale(string id)
    {
        Stats(id, 4);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var theirs = Summon(op, Yeti); var wisp = Summon(op, Wisp);
        Play(g, me, id);
        Check(mine.Damage == 3 && theirs.Damage == 3 && Dead(op, wisp), "3 damage to all minions, both sides");
        Check(me.Hero.Damage == 0 && op.Hero.Damage == 0, "no hero");
        var boosted = New(CardClass.MAGE); var drake = Summon(boosted.Player1, AzureDrake); var foe = Summon(boosted.Player2, Golem);
        Play(boosted, boosted.Player1, id);
        Check(foe.Damage == 4 && drake.Damage == 4, "spell damage: 4");
        Tradeable(id);
    }

    private static void LightbringersHammer()
    {
        Stats("SW_314", 3, 3, 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        Play(g, me, "SW_314");
        me.Hero.Damage = 10;
        Check(HeroCanAttack(me, enemy) && !HeroCanAttack(me, op.Hero), "can attack a minion, not a hero");
        RoundTrip(g, "Lightbringer's Hammer", game =>
        {
            var p = game.Player1;
            HeroAttack(game, p, At<Minion>(game, enemy));
            Check(At<Minion>(game, enemy).Damage == 3 && p.Hero.Damage == 10 - 3 + 4, "Lifesteal: 3 dealt, 3 healed (and 4 taken back)");
        });
        // The rule is the wielder's: the opponent's hero can still attack yours.
        End(g);
        Play(g, op, WarAxe);
        Check(HeroCanAttack(op, me.Hero), "the opponent's hero can attack your hero");
        End(g);
        me.Hero.Weapon.ToBeDestroyed = true;
        g.DeathProcessingAndAuraUpdate();
        Play(g, me, WarAxe);
        Check(HeroCanAttack(me, op.Hero), "once it is gone, your hero can attack heroes again");
    }

    private static void AllianceBannerman()
    {
        Stats("SW_315", 3, 2, 2);
        var g = WithDeck(CardClass.PALADIN, Fireball, Golem); var me = g.Player1; var op = g.Player2;
        var held = Core2026Proof.Add(me, Yeti); var spell = Core2026Proof.Add(me, Fireball);
        var board = Summon(me, Yeti); var theirs = Core2026Proof.Add(op, Yeti);
        int deck = me.DeckZone.Count;
        var bannerman = (Minion)Play(g, me, "SW_315");
        var drawn = me.HandZone.Except(new[] { held, spell }).ToArray();
        Check(me.DeckZone.Count == deck - 1 && drawn.Length == 1 && drawn[0].Card.Id == Golem, "draws a minion (the one minion in a deck of spells)");
        Check(((Minion)drawn[0]).AttackDamage == 8 && ((Minion)drawn[0]).Health == 8 && Has(drawn[0], "SW_315e"), "the drawn minion gets +1/+1 too");
        Check(((Minion)held).AttackDamage == 5 && ((Minion)held).Health == 6 && Has(held, "SW_315e"), "minions in your hand get +1/+1");
        Check(!Has(spell, "SW_315e") && board.AttackDamage == 4 && bannerman.AttackDamage == 2 && !Has(theirs, "SW_315e"),
            "not a spell, not the board, not the opponent's hand");
        var dry = WithDeck(CardClass.PALADIN, Fireball);
        int dryDeck = dry.Player1.DeckZone.Count;
        Play(dry, dry.Player1, "SW_315");
        Check(dry.Player1.DeckZone.Count == dryDeck && dry.Player1.HandZone.Count == 0, "no minion in the deck: no draw");
    }

    private static void AimedShot()
    {
        Stats("SW_321", 3);
        var g = New(CardClass.HUNTER, opponent: CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Golem);
        var shot = Core2026Proof.Add(me, "SW_321");
        Check(CanTarget(me, shot, enemy) && CanTarget(me, shot, op.Hero), "any target");
        PlayHeld(g, me, shot, enemy);
        Check(enemy.Damage == 3 && Has(me.Hero, "SW_321e") && !Has(op.Hero, "SW_321e"), "3 damage; your hero has SW_321e");
        RoundTrip(g, "Aimed Shot", game =>
        {
            var p = game.Player1; var o = game.Player2;
            End(game);
            HeroPower(game, o);
            Check(p.Hero.Damage == 2 && Has(p.Hero, "SW_321e"), "the opponent's Hero Power is not yours, and does not use it");
            End(game);
            HeroPower(game, p);
            Check(o.Hero.Damage == 4 && !Has(p.Hero, "SW_321e"), "your next Hero Power (a turn later) deals 2 more, and uses it");
            End(game); End(game);
            HeroPower(game, p);
            Check(o.Hero.Damage == 6, "the one after deals 2");
        });
        var boosted = New(CardClass.HUNTER); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SW_321", boosted.Player2.Hero);
        Check(boosted.Player2.Hero.Damage == 4, "spell damage: 4");
    }

    private static void Si7Extortion()
    {
        Stats("SW_412", 1);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var fresh = Summon(op, Yeti); var hurt = Summon(op, Golem); hurt.Damage = 1; var mine = Summon(me, Yeti);
        var spell = Core2026Proof.Add(me, "SW_412");
        Check(CanTarget(me, spell, fresh) && CanTarget(me, spell, mine) && CanTarget(me, spell, op.Hero) && !CanTarget(me, spell, hurt),
            "an undamaged character");
        PlayHeld(g, me, spell, fresh);
        Check(fresh.Damage == 3, "3 damage");
        op.Hero.Damage = 1;
        Check(!CanTarget(me, Core2026Proof.Add(me, "SW_412"), op.Hero), "not a damaged hero");
        var boosted = New(CardClass.ROGUE); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SW_412", boosted.Player2.Hero);
        Check(boosted.Player2.Hero.Damage == 4, "spell damage: 4");
        Tradeable("SW_412");
    }

    private static void Composting()
    {
        Stats("SW_437", 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        Play(g, me, "SW_437");
        Check(Has(a, "SW_437e") && Has(b, "SW_437e") && !Has(theirs, "SW_437e") && me.HandZone.Count == 0, "your minions get it; no draw yet");
        RoundTrip(g, "Composting", game =>
        {
            var p = game.Player1; var o = game.Player2;
            int hand = p.HandZone.Count, deck = p.DeckZone.Count, theirHand = o.HandZone.Count;
            Core2026Proof.Kill(game, At<Minion>(game, a));
            Check(p.HandZone.Count == hand + 1 && p.DeckZone.Count == deck - 1, "Deathrattle: draw a card");
            Core2026Proof.Kill(game, At<Minion>(game, theirs));
            Check(o.HandZone.Count == theirHand && p.HandZone.Count == hand + 1, "the enemy minion has none");
        });
        var later = Summon(me, Yeti);
        Check(!Has(later, "SW_437e"), "a minion that came later has none");
    }

    private static void ShardOfTheNaaru(string id)
    {
        Stats(id, 1);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var theirs = Summon(op, Voidwalker); var other = Summon(op, Voidwalker); var mine = Summon(me, Voidwalker);
        Play(g, me, id);
        Check(theirs.IsSilenced && !theirs.HasTaunt && other.IsSilenced, "Silence all enemy minions");
        Check(!mine.IsSilenced && mine.HasTaunt && me.HandZone.Count == 0, "not yours; no draw");
        Tradeable(id);
    }

    private static void ChaosLeech()
    {
        Stats("SW_452", 3);
        // Middle of the hand: 3 damage; Lifesteal heals as much.
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10;
        var enemy = Summon(op, Golem); var mine = Summon(me, Golem);
        Core2026Proof.Add(me, Yeti); var leech = Core2026Proof.Add(me, "SW_452"); Core2026Proof.Add(me, Yeti);
        Check(CanTarget(me, leech, enemy) && CanTarget(me, leech, mine) && !CanTarget(me, leech, op.Hero), "a minion");
        Check(!OutcastRules.AtEdge(leech), "in the middle of the hand");
        PlayHeld(g, me, leech, enemy);
        Check(enemy.Damage == 3 && me.Hero.Damage == 7, "not Outcast: 3 damage, Lifesteal 3");
        // At the edge: 5.
        var edge = New(CardClass.DEMONHUNTER); var e1 = edge.Player1; e1.Hero.Damage = 10;
        var foe = Summon(edge.Player2, Golem);
        Core2026Proof.Add(e1, Yeti); var atEdge = Core2026Proof.Add(e1, "SW_452");
        Check(OutcastRules.AtEdge(atEdge), "at the edge of the hand");
        PlayHeld(edge, e1, atEdge, foe);
        Check(foe.Damage == 5 && e1.Hero.Damage == 5, "Outcast: 5 damage, Lifesteal 5");
        var boosted = New(CardClass.DEMONHUNTER); var b1 = boosted.Player1; Summon(b1, AzureDrake);
        var big = Summon(boosted.Player2, Golem); var small = Summon(boosted.Player2, Golem);
        Play(boosted, b1, "SW_452", big);
        Core2026Proof.Add(b1, Yeti); var mid = Core2026Proof.Add(b1, "SW_452"); Core2026Proof.Add(b1, Yeti);
        PlayHeld(boosted, b1, mid, small);
        Check(big.Damage == 6 && small.Damage == 4, "spell damage: 6 at the edge, 4 in the middle");
    }
}
