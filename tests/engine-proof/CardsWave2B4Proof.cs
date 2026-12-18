using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B4 (CardSets/Standard/Wave2ScholomanceCardsGen.cs, Wave2DarkmoonCardsGen.cs): Scholomance Academy and Darkmoon
// Faire with its mini-set, and the hidden Core copies of five of them. Each card is played in a match and its effect checked: damage
// and its targets (with Spell Damage where the card is a spell, and without it where it is not), healing, Armor, stats and keywords,
// summons by id and slot, draws, costs and their end (in hand, of the Hero Power, paid in Health), Discover and its pool, random
// generation across seeds, Outcast at the edge and in the middle, Combo, deathrattles, triggers on the right side, and for a card with
// a trigger, an aura or a lasting enchantment a clone and snapshot round trip. A hidden Core copy is a reprint row of its original
// (Reprints.ApplyAdded): it plays the original's case under its own id (and CardsWave2Proof.Reprints plays it against the original).
internal static class CardsWave2B4Proof
{
    private static readonly string[] Batch =
    {
        "CORE_DMF_057", "CORE_DMF_060", "CORE_DMF_522", "CORE_SCH_158", "CORE_SCH_312", "DMF_056", "DMF_057", "DMF_060", "DMF_062",
        "DMF_066", "DMF_070", "DMF_071", "DMF_091", "DMF_103", "DMF_110", "DMF_119", "DMF_122", "DMF_189", "DMF_191", "DMF_195",
        "DMF_227", "DMF_519", "DMF_522", "DMF_530", "DMF_531", "DMF_532", "DMF_702", "DMF_704", "DMF_732", "SCH_133", "SCH_138",
        "SCH_158", "SCH_233", "SCH_237", "SCH_244", "SCH_245", "SCH_270", "SCH_300", "SCH_301", "SCH_312", "SCH_333", "SCH_350",
        "SCH_427", "SCH_525", "SCH_526", "SCH_535", "SCH_623", "SCH_705", "SCH_711", "YOP_002", "YOP_022", "YOP_026", "YOP_027",
        "YOP_030", "YOP_033",
    };

    [GroupProof("cards-wave2-b4")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B4 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("SCH_133", "BOT_224"), ("SCH_245", "LOE_003"), ("DMF_060", "KAR_711"), ("DMF_122", "BOT_402"),
            ("DMF_195", "KAR_057"), ("DMF_704", "LOOT_033"), ("YOP_002", "OG_034") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B4", Batch, new (string, Action)[]
        {
            ("CORE_DMF_057", () => Copy("CORE_DMF_057", "DMF_057", LunarEclipse)), ("CORE_DMF_060", () => Copy("CORE_DMF_060", "DMF_060", UmbralOwl)),
            ("CORE_DMF_522", () => Copy("CORE_DMF_522", "DMF_522", Minefield)), ("CORE_SCH_158", () => Copy("CORE_SCH_158", "SCH_158", DemonicStudies)),
            ("CORE_SCH_312", () => Copy("CORE_SCH_312", "SCH_312", TourGuide)),
            ("DMF_056", Ghuun), ("DMF_057", () => LunarEclipse("DMF_057")), ("DMF_060", () => UmbralOwl("DMF_060")), ("DMF_062", Gyreworm),
            ("DMF_066", KnifeVendor), ("DMF_070", DarkmoonRabbit), ("DMF_071", Tenwu), ("DMF_091", WrigglingHorror), ("DMF_103", MaskOfCthun),
            ("DMF_110", FireBreather), ("DMF_119", WickedWhispers), ("DMF_122", MysteryWinner), ("DMF_189", CostumedEntertainer),
            ("DMF_191", Showstopper), ("DMF_195", SnackRun), ("DMF_227", DreadlordsBite), ("DMF_519", PrizePlunderer),
            ("DMF_522", () => Minefield("DMF_522")), ("DMF_530", FeatOfStrength), ("DMF_531", StageHand), ("DMF_532", CircusAmalgam),
            ("DMF_702", Stormstrike), ("DMF_704", CagematchCustodian), ("DMF_732", CenarionWard),
            ("SCH_133", Wolpertinger), ("SCH_138", BlessingOfAuthority), ("SCH_158", () => DemonicStudies("SCH_158")),
            ("SCH_233", DraconicStudies), ("SCH_237", AthleticStudies), ("SCH_244", TeachersPet), ("SCH_245", StewardOfScrolls),
            ("SCH_270", PrimordialStudies), ("SCH_300", CarrionStudies), ("SCH_301", RuneDagger), ("SCH_312", () => TourGuide("SCH_312")),
            ("SCH_333", NatureStudies), ("SCH_350", WandThief), ("SCH_427", LightningBloom), ("SCH_525", InFormation),
            ("SCH_526", LordBarov), ("SCH_535", TidalWave), ("SCH_623", CuttingClass), ("SCH_705", VilefiendTrainer),
            ("SCH_711", PlaguedProtodrake), ("YOP_002", Felsaber), ("YOP_022", Mistrunner), ("YOP_026", ArborUp), ("YOP_027", BolaShot),
            ("YOP_030", FelfireDeadeye), ("YOP_033", Backfire),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword
    private const string Golem = "CS2_186"; // 7/7
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast
    private const string Voidwalker = "CS2_065"; // 1/3 Taunt Demon, cost 1
    private const string MagmaRager = "CS2_118"; // 5/1 Elemental, cost 3
    private const string ManaReservoir = "DAL_748"; // 0/6 Spell Damage +1, cost 2
    private const string SteelRager = "BOT_603"; // 5/1 Rush, cost 4
    private const string AzureDrake = "EX1_284"; // 4/5 Dragon (37.0 rebalance; was 4/4), Spell Damage +1, cost 5
    private const string HarvestGolem = "EX1_556"; // 2/3 Deathrattle, cost 3
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // a 4-Cost spell
    private const string Treant = "DMF_061t2"; // B4's 2/2 Treant row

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

    private static bool CanPlay(Controller player, IPlayable source) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id);

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target?.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

    private static void HeroPower(Game game, Controller player, ICharacter target = null)
    {
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == target?.Id);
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

    // A match whose player 1 deck is Chillwind Yetis with these cards in the middle (not in the opening hand), in this order.
    private static Game WithDeck(CardClass cls, params string[] middle)
    {
        var deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList();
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
            && card[GameTag.DURABILITY] == original[GameTag.DURABILITY], id + " reprints " + originalId + " (same card, same numbers)");
        play(id);
    }

    // A random card a task made: never a wave card (they are in no pool).
    private static bool Pooled(Card card) => card != null && !AddedCards.Contains(card.Id) && !AddedCards.Wave2Support.Contains(card.Id);

    // ------------------------------------------------------------------------------------------------ Darkmoon Faire

    private static void Ghuun()
    {
        Stats("DMF_056", 8, 8, 8);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "DMF_056");
        Check(me.HandZone.Count == 2 && me.DeckZone.Count == deck - 2, "draws 2 cards");
        var drawn = me.HandZone.ToArray();
        Check(drawn.All(p => Has(p, "DMF_056e")), "both drawn cards have DMF_056e");
        var later = Core2026Proof.Add(me, Fireball);
        Check(!Has(later, "DMF_056e"), "a card drawn later does not");
        RoundTrip(g, "G'huun", game =>
        {
            var p = game.Player1;
            p.BaseMana = 10; p.UsedMana = 0;
            var yeti = At<IPlayable>(game, drawn[0]);
            int health = p.Hero.Health;
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == yeti.Id);
            Check(game.Process(task), "the drawn Yeti is played");
            Check(p.Hero.Health == health - 4 && p.UsedMana == 0, "it costs 4 Health, no Mana");
            var fireball = At<IPlayable>(game, later);
            var cast = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == fireball.Id && t.Target?.Id == game.Player2.Hero.Id);
            Check(game.Process(cast) && p.UsedMana == 4 && p.Hero.Health == health - 4, "the card drawn later costs Mana");
            End(game); End(game);
            var other = At<IPlayable>(game, drawn[1]);
            p.UsedMana = 0;
            Check(game.Process(p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == other.Id))
                && p.Hero.Health == health - 8 && p.UsedMana == 0, "the other drawn card still costs Health on a later turn");
        });
    }

    private static void LunarEclipse(string id)
    {
        Stats(id, 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Golem);
        var card = Core2026Proof.Add(me, id);
        Check(!CanTarget(me, card, op.Hero) && !CanTarget(me, card, me.Hero), "a minion only");
        var fireball = Core2026Proof.Add(me, Fireball); var golem = Core2026Proof.Add(me, Golem); var theirs = Core2026Proof.Add(op, Fireball);
        PlayHeld(g, me, card, enemy);
        Check(enemy.Health == 4, "3 damage");
        g.DeathProcessingAndAuraUpdate();
        Check(fireball.Cost == 2 && golem.Cost == 7 && theirs.Cost == 4, "your next spell costs (2) less; a minion and the opponent's spell do not");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            var second = Core2026Proof.Add(p, Fireball);
            game.DeathProcessingAndAuraUpdate();
            Check(second.Cost == 2, "any spell in hand until one is cast");
            PlayHeld(game, p, At<IPlayable>(game, fireball), game.Player2.Hero);
            game.DeathProcessingAndAuraUpdate();
            Check(second.Cost == 4, "only the next spell");
        });
        var boosted = New(CardClass.DRUID); var target = Summon(boosted.Player2, Golem); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, id, target);
        Check(target.Health == 3, "spell damage: Azure Drake's +1 makes it 4");
        var g2 = New(CardClass.DRUID); var me2 = g2.Player1;
        var held = Core2026Proof.Add(me2, Fireball);
        Play(g2, me2, id, Summon(g2.Player2, Golem));
        End(g2); End(g2);
        g2.DeathProcessingAndAuraUpdate();
        Check(held.Cost == 4 && !Has(me2, "DMF_057o"), "this turn only");
    }

    private static void UmbralOwl(string id)
    {
        Stats(id, 7, 4, 4);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var owl = Core2026Proof.Add(me, id);
        Check(owl.Cost == 7, "no spell cast: 7");
        Play(g, me, Fireball, op.Hero);
        Play(g, me, Fireball, op.Hero);
        var theirs = Core2026Proof.Add(op, id);
        Check(owl.Cost == 5 && theirs.Cost == 7, "two spells cast this game: 5; the opponent's cast none");
        End(g); End(g);
        Check(owl.Cost == 5, "this game, not this turn");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            Play(game, p, Fireball, game.Player2.Hero);
            Check(At<IPlayable>(game, owl).Cost == 4, "a third spell: 4");
            PlayHeld(game, p, At<IPlayable>(game, owl));
            var minion = (Minion)At<IPlayable>(game, owl);
            Check(minion.IsRush && CanAttack(p, minion, At<Minion>(game, Summon(game.Player2, Yeti))), "Rush");
        });
    }

    private static void Gyreworm()
    {
        Stats("DMF_062", 3, 3, 2);
        var cold = New(CardClass.SHAMAN); var enemy = Summon(cold.Player2, Golem);
        var none = Core2026Proof.Add(cold.Player1, "DMF_062");
        Check(!CanTarget(cold.Player1, none, enemy), "no Elemental last turn: no target");
        PlayHeld(cold, cold.Player1, none);
        Check(enemy.Health == 7, "and no damage");
        var now = New(CardClass.SHAMAN); var foe = Summon(now.Player2, Golem);
        Play(now, now.Player1, MagmaRager);
        var same = Core2026Proof.Add(now.Player1, "DMF_062");
        Check(!CanTarget(now.Player1, same, foe), "an Elemental this turn is not last turn");
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        Play(g, me, MagmaRager);
        End(g); End(g);
        var target = Summon(op, Golem); Summon(me, AzureDrake);
        var worm = Core2026Proof.Add(me, "DMF_062");
        Check(CanTarget(me, worm, op.Hero) && CanTarget(me, worm, target), "an Elemental last turn: any target");
        PlayHeld(g, me, worm, target);
        Check(target.Health == 4, "3 damage, no spell damage");
        var face = New(CardClass.SHAMAN); Play(face, face.Player1, MagmaRager); End(face); End(face);
        Play(face, face.Player1, "DMF_062", face.Player2.Hero);
        Check(face.Player2.Hero.Health == 27, "a hero too");
    }

    private static void KnifeVendor()
    {
        Stats("DMF_066", 4, 3, 4);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var theirs = Summon(op, Yeti); Summon(me, AzureDrake);
        Play(g, me, "DMF_066");
        Check(me.Hero.Health == 26 && op.Hero.Health == 26, "4 damage to each hero, no spell damage");
        Check(mine.Health == 5 && theirs.Health == 5, "no minion is hit");
    }

    private static void DarkmoonRabbit()
    {
        Stats("DMF_070", 10, 1, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var left = Summon(op, Golem); var middle = Summon(op, Golem); var right = Summon(op, Golem); var far = Summon(op, Golem);
        var rabbit = (Minion)Play(g, me, "DMF_070");
        Check(rabbit.IsRush && rabbit.Poisonous && rabbit.Card.IsRace(Race.BEAST) && rabbit.Card[CombatRules.Cleave] == 1,
            "a Beast with Rush, Poisonous and the engine's cleave rule");
        Check(CanAttack(me, rabbit, middle) && !CanAttack(me, rabbit, op.Hero), "Rush: a minion on the turn it is played");
        RoundTrip(g, "Darkmoon Rabbit", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, rabbit), At<Minion>(game, middle));
            game.DeathProcessingAndAuraUpdate();
            var o = game.Player2;
            Check(Dead(o, At<Minion>(game, middle)) && Dead(o, At<Minion>(game, left)) && Dead(o, At<Minion>(game, right)),
                "Poisonous on the target and on the minions next to it");
            Check(!Dead(o, At<Minion>(game, far)) && At<Minion>(game, far).Health == 7, "the far one is untouched");
        });
    }

    private static void Tenwu()
    {
        Stats("DMF_071", 2, 3, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(me, Golem); var enemy = Summon(op, Golem);
        var tenwu = Core2026Proof.Add(me, "DMF_071");
        Check(CanTarget(me, tenwu, golem) && !CanTarget(me, tenwu, enemy) && !CanTarget(me, tenwu, me.Hero), "a friendly minion");
        PlayHeld(g, me, tenwu, golem);
        Check(me.HandZone.Contains(golem) && !me.BoardZone.Contains(golem) && me.BoardZone.Contains((Minion)tenwu), "returns it to your hand");
        Check(golem.Cost == 1 && Has(golem, "DMF_071e"), "it costs (1), with DMF_071e");
        RoundTrip(g, "Tenwu", game =>
        {
            var held = At<IPlayable>(game, golem);
            End(game);
            Check(held.Cost == 7 && !Has(held, "DMF_071e"), "this turn only");
            End(game);
            Check(held.Cost == 7, "and not on the next turn");
        });
        var played = New(CardClass.ROGUE); var mine = Summon(played.Player1, Golem);
        Play(played, played.Player1, "DMF_071", mine);
        var back = (IPlayable)mine;
        PlayHeld(played, played.Player1, back);
        Check(played.Player1.UsedMana == 1, "played again this turn for 1");
        var empty = New(CardClass.ROGUE);
        Play(empty, empty.Player1, "DMF_071");
        Check(empty.Player1.BoardZone.Count == 1, "no friendly minion: played without a target");
    }

    private static void WrigglingHorror()
    {
        Stats("DMF_091", 2, 2, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var a = Summon(me, Yeti); var b = Summon(me, Yeti); var c = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var horror = PlayAt(g, me, "DMF_091", 1);
        Check(new[] { a, b }.All(m => m.AttackDamage == 5 && m.Health == 6 && Has(m, "DMF_091e2") && !m.HasTaunt),
            "the minions next to it get +1/+1 (no Taunt, as EX1_093e has)");
        Check(c.AttackDamage == 4 && c.Health == 5 && horror.AttackDamage == 2 && horror.Health == 1
            && enemy.AttackDamage == 4 && enemy.Health == 5, "itself, the far one and the enemy's do not");
    }

    private static void MaskOfCthun()
    {
        Stats("DMF_103", 7);
        var spread = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.DEMONHUNTER, seed); var me = g.Player1; var op = g.Player2;
            var enemies = new ICharacter[] { op.Hero, Summon(op, Golem), Summon(op, Golem) };
            var mine = Summon(me, Golem);
            Play(g, me, "DMF_103");
            Check(Taken(enemies) == 10, "10 damage split among the enemies");
            Check(mine.Damage == 0 && me.Hero.Damage == 0, "never a friendly character");
            spread.Add(op.Hero.Damage);
        }
        Check(spread.Count > 1, "the split is random");
        var boosted = New(CardClass.DEMONHUNTER); var foes = new ICharacter[] { boosted.Player2.Hero, Summon(boosted.Player2, Golem) };
        Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "DMF_103");
        Check(Taken(foes) == 11, "spell damage: Azure Drake's +1 adds a missile (11)");
    }

    private static void FireBreather()
    {
        Stats("DMF_110", 4, 4, 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var imp = Summon(me, Voidwalker); var theirs = Summon(op, Yeti); var theirDemon = Summon(op, Voidwalker);
        Summon(me, AzureDrake);
        var breather = (Minion)Play(g, me, "DMF_110");
        Check(mine.Health == 3 && theirs.Health == 3, "2 damage to the minions of both sides, no spell damage");
        Check(imp.Health == 3 && theirDemon.Health == 3 && breather.Health == 3 && breather.Card.IsRace(Race.DEMON), "Demons (itself too) are spared");
        Check(me.Hero.Damage == 0 && op.Hero.Damage == 0, "no hero");
    }

    private static void WickedWhispers()
    {
        Stats("DMF_119", 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var golem = Core2026Proof.Add(me, Golem); var fireball = Core2026Proof.Add(me, Fireball);
        var mine = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        Play(g, me, "DMF_119");
        Check(!me.HandZone.Contains(fireball) && me.GraveyardZone.Contains(fireball) && me.HandZone.Contains(golem), "discards the lowest Cost card");
        Check(mine.AttackDamage == 5 && mine.Health == 6 && Has(mine, "DMF_119e") && theirs.AttackDamage == 4 && theirs.Health == 5,
            "your minions get +1/+1; the enemy's do not");
        var empty = New(CardClass.WARLOCK); var only = Summon(empty.Player1, Yeti);
        Play(empty, empty.Player1, "DMF_119");
        Check(only.AttackDamage == 5, "an empty hand: the buff still happens");
    }

    private static void MysteryWinner()
    {
        Stats("DMF_122", 1, 1, 1);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        Play(g, me, "DMF_122");
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.IsSecret && c.Class == CardClass.HUNTER) && offered.All(Pooled), "Discover: three Hunter Secrets");
        string picked = offered[1].Id;
        Pick(g, me, me.Choice.Choices[1]);
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == picked, "the picked Secret is in hand");
    }

    private static void CostumedEntertainer()
    {
        Stats("DMF_189", 2, 1, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var yeti = Core2026Proof.Add(me, Yeti); var fireball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Yeti);
        Play(g, me, "DMF_189");
        Check(Has(yeti, "DMF_189e") && ((Minion)yeti).AttackDamage == 6 && ((Minion)yeti).Health == 7, "the minion in your hand gets +2/+2");
        Check(!Has(fireball, "DMF_189e") && !Has(theirs, "DMF_189e"), "not a spell, not the opponent's minion");
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 10; seed++)
        {
            var r = New(CardClass.MAGE, seed); var a = Core2026Proof.Add(r.Player1, Yeti); var b = Core2026Proof.Add(r.Player1, Golem);
            Play(r, r.Player1, "DMF_189");
            var buffed = new[] { a, b }.Where(p => Has(p, "DMF_189e")).ToArray();
            Check(buffed.Length == 1, "one minion");
            seen.Add(buffed[0].Card.Id);
        }
        Check(seen.Count == 2, "a random one");
    }

    private static void Showstopper()
    {
        Stats("DMF_191", 2, 3, 2);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Voidwalker); var theirs = Summon(op, Voidwalker);
        var stopper = (Minion)Play(g, me, "DMF_191");
        Check(!mine.IsSilenced && !theirs.IsSilenced, "nothing until it dies");
        RoundTrip(g, "Showstopper", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, stopper));
            Check(At<Minion>(game, mine).IsSilenced && !At<Minion>(game, mine).HasTaunt && At<Minion>(game, theirs).IsSilenced
                && !At<Minion>(game, theirs).HasTaunt, "Deathrattle: Silence the minions of both sides");
        });
    }

    private static void SnackRun()
    {
        Stats("DMF_195", 2);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        me.Hero.Damage = 20;
        Play(g, me, "DMF_195");
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL) && offered.All(Pooled), "Discover: three spells");
        int pick = me.Choice.Choices.OrderByDescending(id => g.IdEntityDic[id].Card.Cost).First();
        int cost = g.IdEntityDic[pick].Card.Cost;
        Check(cost > 0, "a spell with a Cost");
        Pick(g, me, pick);
        Check(me.HandZone.Count == 1 && me.HandZone[0].Id == pick && me.Hero.Health == 10 + cost, "restores Health equal to its Cost");
    }

    private static void DreadlordsBite()
    {
        Stats("DMF_227", 3, 3, 2);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var theirs = Summon(op, Golem); var mine = Summon(me, Golem); Summon(me, AzureDrake);
        Core2026Proof.Add(me, Wisp);
        var edge = Core2026Proof.Add(me, "DMF_227");
        PlayHeld(g, me, edge);
        Check(me.Hero.Weapon?.Card.Id == "DMF_227" && me.Hero.Weapon.AttackDamage == 3 && me.Hero.Weapon.Durability == 2, "equips a 3/2");
        Check(op.Hero.Health == 29 && theirs.Health == 6, "Outcast: 1 damage to each enemy, no spell damage");
        Check(me.Hero.Health == 30 && mine.Health == 7, "never a friendly character");
        var g2 = New(CardClass.DEMONHUNTER); var me2 = g2.Player1;
        var foe = Summon(g2.Player2, Golem);
        Core2026Proof.Add(me2, Wisp);
        var middle = Core2026Proof.Add(me2, "DMF_227");
        Core2026Proof.Add(me2, Wisp);
        PlayHeld(g2, me2, middle);
        Check(g2.Player2.Hero.Health == 30 && foe.Health == 7, "played from the middle: nothing");
    }

    private static void PrizePlunderer()
    {
        Stats("DMF_519", 1, 2, 1);
        var cold = New(CardClass.ROGUE); var enemy = Summon(cold.Player2, Golem);
        var first = Core2026Proof.Add(cold.Player1, "DMF_519");
        Check(!CanTarget(cold.Player1, first, enemy), "no Combo: no target");
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var target = Summon(op, Golem); Summon(me, AzureDrake);
        Play(g, me, Wisp); Play(g, me, Wisp);
        var plunderer = Core2026Proof.Add(me, "DMF_519");
        Check(!CanTarget(me, plunderer, op.Hero) && CanTarget(me, plunderer, target), "Combo: a minion, not a hero");
        PlayHeld(g, me, plunderer, target);
        Check(target.Health == 5, "two other cards played this turn: 2 damage, no spell damage");
        var three = New(CardClass.ROGUE); var big = Summon(three.Player2, Golem);
        Play(three, three.Player1, Wisp); Play(three, three.Player1, Wisp); Play(three, three.Player1, Wisp);
        Play(three, three.Player1, "DMF_519", big);
        Check(big.Health == 4, "three: 3");
    }

    private static void Minefield(string id)
    {
        Stats(id, 2);
        var spread = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1; var op = g.Player2;
            var minions = new ICharacter[] { Summon(op, Golem), Summon(op, Golem), Summon(me, Golem) };
            Play(g, me, id);
            Check(Taken(minions) == 5 && me.Hero.Damage == 0 && op.Hero.Damage == 0, "5 damage split among all minions, both sides; no hero");
            spread.Add(minions[2].Damage);
        }
        Check(spread.Count > 1, "the split is random, a friendly minion too");
        var boosted = New(CardClass.WARRIOR); var drake = Summon(boosted.Player1, AzureDrake);
        var all = new ICharacter[] { Summon(boosted.Player2, Golem), Summon(boosted.Player2, Golem), drake };
        Play(boosted, boosted.Player1, id);
        Check(Taken(all) == 6, "spell damage: Azure Drake's +1 adds a hit (6)");
    }

    private static void FeatOfStrength()
    {
        Stats("DMF_530", 3);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var taunt = Core2026Proof.Add(me, Voidwalker); var yeti = Core2026Proof.Add(me, Yeti); var theirs = Core2026Proof.Add(op, Voidwalker);
        Play(g, me, "DMF_530");
        Check(Has(taunt, "DMF_530e") && ((Minion)taunt).AttackDamage == 6 && ((Minion)taunt).Health == 8, "the Taunt minion in your hand gets +5/+5");
        Check(!Has(yeti, "DMF_530e") && !Has(theirs, "DMF_530e"), "not a minion without Taunt, not the opponent's");
        for (int seed = 2; seed <= 10; seed++)
        {
            var r = New(CardClass.WARRIOR, seed); var t = Core2026Proof.Add(r.Player1, Voidwalker); var y = Core2026Proof.Add(r.Player1, Yeti);
            Play(r, r.Player1, "DMF_530");
            Check(Has(t, "DMF_530e") && !Has(y, "DMF_530e"), "always the Taunt minion (seed " + seed + ")");
        }
    }

    private static void StageHand()
    {
        Stats("DMF_531", 2, 3, 2);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var yeti = Core2026Proof.Add(me, Yeti); var fireball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Yeti);
        var hand = (Minion)Play(g, me, "DMF_531");
        Check(hand.Card.IsRace(Race.MECHANICAL), "a Mech");
        Check(Has(yeti, "DMF_531e") && ((Minion)yeti).AttackDamage == 5 && ((Minion)yeti).Health == 6, "the minion in your hand gets +1/+1");
        Check(!Has(fireball, "DMF_531e") && !Has(theirs, "DMF_531e"), "not a spell, not the opponent's minion");
    }

    private static void CircusAmalgam()
    {
        Stats("DMF_532", 4, 4, 5);
        var g = New(); var me = g.Player1;
        var amalgam = (Minion)Play(g, me, "DMF_532");
        Check(amalgam.HasTaunt, "Taunt");
        foreach (var race in new[] { Race.BEAST, Race.DEMON, Race.DRAGON, Race.ELEMENTAL, Race.MECHANICAL, Race.MURLOC, Race.PIRATE, Race.TOTEM })
            Check(amalgam.IsRace(race), "every minion type: " + race);
        Check(SabberStoneCore.src.Loader.CardDefs.Instance.Get["DMF_532"].Power == null, "no power");
    }

    private static void Stormstrike()
    {
        Stats("DMF_702", 3);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Golem);
        var card = Core2026Proof.Add(me, "DMF_702");
        Check(!CanTarget(me, card, op.Hero) && !CanTarget(me, card, me.Hero), "a minion only");
        PlayHeld(g, me, card, enemy);
        Check(enemy.Health == 4, "3 damage");
        Check(me.Hero.AttackDamage == 3 && Has(me.Hero, "DMF_702e") && op.Hero.AttackDamage == 0, "your hero gets +3 Attack");
        RoundTrip(g, "Stormstrike", game =>
        {
            var p = game.Player1;
            HeroAttack(game, p, game.Player2.Hero);
            Check(game.Player2.Hero.Health == 27, "the hero attacks for 3");
            End(game);
            Check(p.Hero.AttackDamage == 0 && !Has(p.Hero, "DMF_702e"), "this turn only");
        });
        var boosted = New(CardClass.SHAMAN); var target = Summon(boosted.Player2, Golem); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "DMF_702", target);
        Check(target.Health == 3, "spell damage: Azure Drake's +1 makes it 4");
    }

    private static void CagematchCustodian()
    {
        Stats("DMF_704", 2, 2, 2);
        var g = WithDeck(CardClass.SHAMAN, WarAxe); var me = g.Player1;
        int deck = me.DeckZone.Count;
        var custodian = (Minion)Play(g, me, "DMF_704");
        Check(custodian.Card.IsRace(Race.ELEMENTAL), "an Elemental");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == WarAxe && me.DeckZone.Count == deck - 1, "draws the weapon from the deck");
        var none = New(CardClass.SHAMAN);
        Play(none, none.Player1, "DMF_704");
        Check(none.Player1.HandZone.Count == 0, "no weapon in the deck: nothing drawn");
    }

    private static void CenarionWard()
    {
        Stats("DMF_732", 8);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.DRUID, seed); var me = g.Player1;
            Play(g, me, "DMF_732");
            Check(me.Hero.Armor == 8, "8 Armor");
            Check(me.BoardZone.Count == 1 && me.BoardZone[0].Card.Cost == 8 && me.BoardZone[0].Card.Type == CardType.MINION
                && Pooled(me.BoardZone[0].Card) && g.Player2.BoardZone.Count == 0, "summons a random 8-Cost minion for you, never a wave card");
            seen.Add(me.BoardZone[0].Card.Id);
        }
        Check(seen.Count > 3, "the minion is random: " + seen.Count + " different ones over 12 seeds");
    }

    private static void Felsaber()
    {
        Stats("YOP_002", 4, 5, 6);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var saber = (Minion)Play(g, me, "YOP_002");
        Check(saber.Card.IsRace(Race.DEMON), "a Demon");
        End(g); End(g);
        var enemy = Summon(op, Yeti);
        Check(!CanAttack(me, saber, op.Hero) && !CanAttack(me, saber, enemy), "can't attack before the hero has");
        RoundTrip(g, "Felsaber", game =>
        {
            var p = game.Player1;
            Play(game, p, WarAxe);
            HeroAttack(game, p, game.Player2.Hero);
            Check(CanAttack(p, At<Minion>(game, saber), game.Player2.Hero), "after the hero attacked: it can");
            End(game); End(game);
            Check(!CanAttack(p, At<Minion>(game, saber), game.Player2.Hero), "only this turn");
        });
    }

    private static void Mistrunner()
    {
        Stats("YOP_022", 5, 4, 4);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var runner = Core2026Proof.Add(me, "YOP_022");
        Check(CanTarget(me, runner, yeti) && !CanTarget(me, runner, enemy) && !CanTarget(me, runner, me.Hero), "a friendly minion");
        PlayHeld(g, me, runner, yeti);
        Check(yeti.AttackDamage == 7 && yeti.Health == 8 && Has(yeti, "YOP_022e") && !yeti.HasTaunt, "+3/+3");
        Check(me.OverloadOwed == 1, "Overload: (1)");
        var alone = New(CardClass.SHAMAN);
        Play(alone, alone.Player1, "YOP_022");
        Check(alone.Player1.BoardZone.Count == 1, "no friendly minion: played without a target");
    }

    private static void ArborUp()
    {
        Stats("YOP_026", 5);
        var token = Cards.FromId(Treant);
        Check(token.Type == CardType.MINION && token.ATK == 2 && token.Health == 2 && !token.Collectible && token[GameTag.CARDRACE] == 0, "DMF_061t2 is a 2/2 Treant");
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        Play(g, me, "YOP_026");
        var treants = me.BoardZone.Where(m => m.Card.Id == Treant).ToArray();
        Check(treants.Length == 2 && me.BoardZone.Count == 3, "summons two Treants");
        Check(treants.All(t => t.AttackDamage == 4 && t.Health == 3) && yeti.AttackDamage == 6 && yeti.Health == 6 && Has(yeti, "YOP_026e"),
            "then your minions get +2/+1, the new Treants too");
        Check(enemy.AttackDamage == 4 && enemy.Health == 5, "not the enemy's");
        var full = New(CardClass.DRUID);
        for (int i = 0; i < 7; i++) Summon(full.Player1, Wisp);
        Check(!CanPlay(full.Player1, Core2026Proof.Add(full.Player1, "YOP_026")), "a full board: not playable");
    }

    private static void BolaShot()
    {
        Stats("YOP_027", 2);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var a = Summon(op, Golem); var b = Summon(op, Golem); var c = Summon(op, Golem); var d = Summon(op, Golem);
        var card = Core2026Proof.Add(me, "YOP_027");
        Check(!CanTarget(me, card, op.Hero), "a minion only");
        PlayHeld(g, me, card, b);
        Check(b.Health == 6 && a.Health == 5 && c.Health == 5 && d.Health == 7 && op.Hero.Health == 30, "1 to it and 2 to its neighbours");
        var boosted = New(CardClass.HUNTER); var x = Summon(boosted.Player2, Golem); var y = Summon(boosted.Player2, Golem);
        Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "YOP_027", x);
        Check(x.Health == 5 && y.Health == 4, "spell damage: 2 and 3");
        var friendly = New(CardClass.HUNTER); var f = Summon(friendly.Player1, Golem);
        Play(friendly, friendly.Player1, "YOP_027", f);
        Check(f.Health == 6, "a friendly minion too");
    }

    private static void FelfireDeadeye()
    {
        Stats("YOP_030", 2, 2, 3);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        Check(me.Hero.HeroPower.Cost == 2 && op.Hero.HeroPower.Cost == 2, "Hero Powers cost (2)");
        var deadeye = (Minion)Play(g, me, "YOP_030");
        g.DeathProcessingAndAuraUpdate();
        Check(me.Hero.HeroPower.Cost == 1 && op.Hero.HeroPower.Cost == 2, "yours costs (1) less; the opponent's does not");
        RoundTrip(g, "Felfire Deadeye", game =>
        {
            var p = game.Player1;
            p.UsedMana = 0;
            HeroPower(game, p);
            Check(p.UsedMana == 1 && game.Player2.Hero.Health == 28, "used for 1");
            Core2026Proof.Kill(game, At<Minion>(game, deadeye));
            game.DeathProcessingAndAuraUpdate();
            Check(p.Hero.HeroPower.Cost == 2, "gone with it");
        });
        var two = New(CardClass.HUNTER);
        Play(two, two.Player1, "YOP_030"); Play(two, two.Player1, "YOP_030");
        two.DeathProcessingAndAuraUpdate();
        Check(two.Player1.Hero.HeroPower.Cost == 0, "two of them: (2) less, so (1) less each, not a set Cost");
    }

    private static void Backfire()
    {
        Stats("YOP_033", 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        int deck = me.DeckZone.Count;
        Play(g, me, "YOP_033");
        Check(me.HandZone.Count == 3 && me.DeckZone.Count == deck - 3, "draws 3 cards");
        Check(me.Hero.Health == 27 && op.Hero.Health == 30, "3 damage to your hero");
        var boosted = New(CardClass.WARLOCK); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "YOP_033");
        Check(boosted.Player1.Hero.Health == 26, "spell damage: Azure Drake's +1 makes it 4");
    }

    // ------------------------------------------------------------------------------------------------ Scholomance Academy

    private static void Wolpertinger()
    {
        Stats("SCH_133", 1, 1, 1);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var left = Summon(me, Yeti);
        var right = Summon(me, Golem);
        var wolp = PlayAt(g, me, "SCH_133", 1);
        var board = me.BoardZone.ToArray();
        Check(board.Length == 4 && board[0] == left && board[1] == wolp && board[2].Card.Id == "SCH_133" && board[2].AttackDamage == 1
            && board[2].Health == 1 && board[3] == right && op.BoardZone.Count == 0, "summons a copy of itself on its right");
        Check(wolp.Card.IsRace(Race.BEAST), "a Beast");
    }

    private static void BlessingOfAuthority()
    {
        Stats("SCH_138", 5);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Golem);
        var card = Core2026Proof.Add(me, "SCH_138");
        Check(CanTarget(me, card, enemy) && !CanTarget(me, card, me.Hero), "any minion, no hero");
        PlayHeld(g, me, card, yeti);
        Check(yeti.AttackDamage == 12 && yeti.Health == 13 && Has(yeti, "SCH_138e") && Has(yeti, "SCH_138e2"), "+8/+8");
        RoundTrip(g, "Blessing of Authority", game =>
        {
            var p = game.Player1; var y = At<Minion>(game, yeti);
            y.IsExhausted = false;
            Check(!CanAttack(p, y, game.Player2.Hero) && CanAttack(p, y, At<Minion>(game, enemy)), "it can't attack heroes this turn; a minion it can");
            End(game); End(game);
            Check(CanAttack(p, y, game.Player2.Hero) && y.AttackDamage == 12 && !Has(y, "SCH_138e2"), "next turn it can, and keeps +8/+8");
        });
        var theirs = New(CardClass.PALADIN); var foe = Summon(theirs.Player2, Yeti);
        Play(theirs, theirs.Player1, "SCH_138", foe);
        Check(foe.AttackDamage == 12, "an enemy minion too");
    }

    // A "Studies" card: Discover a card the rule admits; the next one costs (1) less until a friendly one is played.
    private static void Studies(string id, CardClass cls, string enchantment, Func<Card, bool> admits, string matching, string other, string label)
    {
        Stats(id, 1);
        var g = New(cls); var me = g.Player1; var op = g.Player2;
        var held = Core2026Proof.Add(me, matching); var plain = Core2026Proof.Add(me, other); var theirs = Core2026Proof.Add(op, matching);
        int heldCost = held.Cost, plainCost = plain.Cost;
        Play(g, me, id);
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(admits) && offered.All(Pooled) && offered.Select(c => c.Id).Distinct().Count() == 3,
            "Discover: three different " + label);
        // A card whose own aura sets its Cost (a Giant) is not picked: its Cost moves with the hand.
        int pick = me.Choice.Choices.FirstOrDefault(c => g.IdEntityDic[c].Card.Power?.Aura == null && g.IdEntityDic[c].Card.Cost > 0);
        if (pick == 0) pick = me.Choice.Choices[0];
        Pick(g, me, pick);
        var picked = (IPlayable)g.IdEntityDic[pick];
        g.DeathProcessingAndAuraUpdate();
        int pickedCost = picked.Cost;
        Check(me.HandZone.Contains(picked) && Has(me, enchantment), "the picked card is in hand; the controller has " + enchantment);
        Check(held.Cost == heldCost - 1 && (pickedCost == picked.Card.Cost - 1 || picked.Card.Power?.Aura != null),
            "the next one costs (1) less, the picked one and one held");
        Check(plain.Cost == plainCost && theirs.Cost == heldCost, "not a card the rule does not admit, not the opponent's");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            var first = At<IPlayable>(game, held);
            PlayHeld(game, p, first, first.Card.Type == CardType.SPELL ? game.Player2.Hero : null);
            game.DeathProcessingAndAuraUpdate();
            Check((At<IPlayable>(game, picked).Cost == pickedCost + 1 || pickedCost == 0) && !Has(p, enchantment),
                "one played: the rest cost their own Cost again");
        });
        for (int seed = 2; seed <= 7; seed++)
        {
            var r = New(cls, seed);
            Play(r, r.Player1, id);
            var offers = Offered(r, r.Player1);
            Check(offers.Length == 3 && offers.All(admits) && offers.All(Pooled), "every offer is one of the " + label + " (seed " + seed + ")");
        }
        var later = New(cls); var p2 = later.Player1;
        Play(later, p2, id);
        Pick(later, p2, p2.Choice.Choices[1]);
        Play(later, p2, other, Cards.FromId(other).Type == CardType.SPELL ? later.Player2.Hero : null);
        var after = Core2026Proof.Add(p2, matching);
        later.DeathProcessingAndAuraUpdate();
        Check(after.Cost == heldCost - 1, "a card the rule does not admit leaves the discount; a card drawn later gets it");
        End(later);
        // The removal is the controller's own play (FRIENDLY): the opponent playing a matching card on their turn keeps it.
        Play(later, later.Player2, matching, Cards.FromId(matching).Type == CardType.SPELL ? p2.Hero : null);
        End(later);
        later.DeathProcessingAndAuraUpdate();
        Check(after.Cost == heldCost - 1 && Has(p2, enchantment), "not this turn only, nor used up by the opponent's: the next one of yours");
    }

    private static void DemonicStudies(string id) => Studies(id, CardClass.WARLOCK, "SCH_158e", c => c.IsRace(Race.DEMON), Voidwalker, Yeti, "Demons");

    private static void DraconicStudies() => Studies("SCH_233", CardClass.PRIEST, "SCH_233e", c => c.IsRace(Race.DRAGON), AzureDrake, Yeti, "Dragons");

    private static void AthleticStudies() => Studies("SCH_237", CardClass.WARRIOR, "SCH_237e",
        c => c.Type == CardType.MINION && c[GameTag.RUSH] == 1, SteelRager, Yeti, "Rush minions");

    private static void PrimordialStudies() => Studies("SCH_270", CardClass.MAGE, "SCH_270e",
        c => c.Type == CardType.MINION && c[GameTag.SPELLPOWER] > 0, ManaReservoir, Yeti, "Spell Damage minions");

    // Played by a Warrior: its class has weapons with a Deathrattle, which the Discover must not offer.
    private static void CarrionStudies() => Studies("SCH_300", CardClass.WARRIOR, "SCH_300e",
        c => c.Type == CardType.MINION && c[GameTag.DEATHRATTLE] == 1, HarvestGolem, Yeti, "Deathrattle minions");

    private static void NatureStudies() => Studies("SCH_333", CardClass.DRUID, "SCH_333e", c => c.Type == CardType.SPELL, Fireball, Yeti, "spells");

    private static void TeachersPet()
    {
        Stats("SCH_244", 5, 4, 5);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.HUNTER, seed); var me = g.Player1; var op = g.Player2;
            var left = Summon(me, Yeti); var right = Summon(me, Yeti); var pet = PlayAt(g, me, "SCH_244", 1);
            Check(pet.HasTaunt && pet.Card.IsRace(Race.BEAST), "a Beast with Taunt");
            if (seed == 1)
                RoundTrip(g, "Teacher's Pet", game => Core2026Proof.Kill(game, At<Minion>(game, pet)));
            else
                Core2026Proof.Kill(g, pet);
            var summoned = me.BoardZone.ToArray();
            Check(summoned.Length == 3 && summoned[0] == left && summoned[2] == right, "Deathrattle: a minion in its place");
            var beast = summoned[1].Card;
            Check(beast.Cost == 3 && beast.IsRace(Race.BEAST) && beast.Type == CardType.MINION && Pooled(beast) && op.BoardZone.Count == 0,
                "a random 3-Cost Beast for you, never a wave card");
            seen.Add(beast.Id);
        }
        Check(seen.Count > 2, "the Beast is random: " + seen.Count + " different ones over 12 seeds");
    }

    private static void StewardOfScrolls()
    {
        Stats("SCH_245", 5, 4, 4);
        var g = New(CardClass.MAGE); var me = g.Player1;
        var steward = (Minion)Play(g, me, "SCH_245");
        Check(steward.Card.IsRace(Race.ELEMENTAL) && me.CurrentSpellPower == 1 && g.Player2.CurrentSpellPower == 0, "an Elemental with Spell Damage +1");
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL) && offered.All(Pooled), "Discover: three spells");
        int pick = me.Choice.Choices[2];
        Pick(g, me, pick);
        Check(me.HandZone.Count == 1 && me.HandZone[0].Id == pick, "the picked spell is in hand");
        var kinds = new HashSet<bool>();
        for (int seed = 2; seed <= 8; seed++)
        {
            var r = New(CardClass.MAGE, seed);
            Play(r, r.Player1, "SCH_245");
            foreach (var c in Offered(r, r.Player1)) { Check(c.Type == CardType.SPELL, "spells only"); kinds.Add(c.IsSecret); }
        }
        Check(kinds.Contains(false), "any spell, not only Secrets");
    }

    private static void RuneDagger()
    {
        Stats("SCH_301", 2, 1, 3);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        Play(g, me, "SCH_301");
        Check(me.Hero.Weapon?.Card.Id == "SCH_301" && me.CurrentSpellPower == 0, "equipped; no Spell Damage yet");
        var mine = Summon(me, Yeti); var enemy = Summon(op, Golem);
        Core2026Proof.Attack(g, mine, enemy);
        Check(me.CurrentSpellPower == 0, "a minion's attack does not count");
        RoundTrip(g, "Rune Dagger", game =>
        {
            var p = game.Player1; var o = game.Player2;
            HeroAttack(game, p, o.Hero);
            Check(p.CurrentSpellPower == 1 && Has(p, "SCH_301e") && o.CurrentSpellPower == 0, "after your hero attacks: Spell Damage +1");
            Play(game, p, Fireball, o.Hero);
            Check(o.Hero.Health == 30 - 1 - 7, "a Fireball deals 7");
            Check(p.CurrentSpellPower == 1, "not used up by a spell");
            End(game);
            Check(p.CurrentSpellPower == 0 && !Has(p, "SCH_301e"), "this turn only");
        });
        // The trigger is the wielder's hero's attack (HERO): the opponent's hero attacking on their turn gives neither side anything.
        Play(g, op, WarAxe);
        HeroAttack(g, op, me.Hero);
        Check(me.CurrentSpellPower == 0 && !Has(me, "SCH_301e") && op.CurrentSpellPower == 0 && !Has(op, "SCH_301e"),
            "the opponent's hero attack does not count");
    }

    private static void TourGuide(string id)
    {
        Stats(id, 1, 1, 1);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Play(g, me, id);
        Check(me.Hero.HeroPower.Cost == 0 && op.Hero.HeroPower.Cost == 2, "your next Hero Power costs (0); the opponent's does not");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            End(game); End(game);
            Check(p.Hero.HeroPower.Cost == 0, "until it is used, past the turn");
            p.UsedMana = 0;
            HeroPower(game, p);
            Check(p.UsedMana == 0 && p.Hero.Armor == 2, "used for 0");
            End(game); End(game);
            Check(p.Hero.HeroPower.Cost == 2, "only the next one");
        });
    }

    private static void WandThief()
    {
        Stats("SCH_350", 1, 1, 2);
        var cold = New(CardClass.ROGUE);
        Play(cold, cold.Player1, "SCH_350");
        Check(cold.Player1.Choice == null, "no Combo: no Discover");
        var g = New(CardClass.ROGUE); var me = g.Player1;
        Play(g, me, Wisp);
        Play(g, me, "SCH_350");
        var offered = Offered(g, me);
        Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL && c.Class == CardClass.MAGE) && offered.All(Pooled),
            "Combo: Discover three Mage spells (for a Rogue)");
        int pick = me.Choice.Choices[0];
        Pick(g, me, pick);
        Check(me.HandZone.Count == 1 && me.HandZone[0].Id == pick, "the picked spell is in hand");
    }

    private static void LightningBloom()
    {
        Stats("SCH_427", 0);
        var g = New(CardClass.SHAMAN); var me = g.Player1;
        var bloom = Core2026Proof.Add(me, "SCH_427");
        me.BaseMana = 10; me.UsedMana = 7;
        var task = me.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == bloom.Id);
        Check(g.Process(task), "played for 0");
        Check(me.UsedMana == 5 && me.RemainingMana == 5, "refreshes 2 Mana Crystals");
        Check(me.OverloadOwed == 2, "Overload: (2)");
        var low = New(CardClass.SHAMAN); var p = low.Player1;
        var second = Core2026Proof.Add(p, "SCH_427");
        p.UsedMana = 1;
        Check(low.Process(p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == second.Id)) && p.UsedMana == 0,
            "never below none used");
    }

    private static void InFormation()
    {
        Stats("SCH_525", 2);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.WARRIOR, seed); var me = g.Player1;
            Play(g, me, "SCH_525");
            var added = me.HandZone.Select(p => p.Card).ToArray();
            Check(added.Length == 2 && added.All(c => c.Type == CardType.MINION && c[GameTag.TAUNT] == 1 && Pooled(c)) && g.Player2.HandZone.Count == 0,
                "adds 2 random Taunt minions to your hand");
            foreach (var c in added) seen.Add(c.Id);
        }
        Check(seen.Count > 4, "random: " + seen.Count + " different ones");
    }

    private static void LordBarov()
    {
        Stats("SCH_526", 3, 3, 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Golem); var theirs = Summon(op, Golem);
        theirs.Damage = 2;
        var barov = (Minion)Play(g, me, "SCH_526");
        Check(mine.Health == 1 && theirs.Health == 1 && Has(mine, "SCH_526e") && Has(theirs, "SCH_526e"),
            "the Health of the other minions of both sides is 1");
        Check(barov.Health == 2 && !Has(barov, "SCH_526e") && mine.AttackDamage == 7, "not its own; Attack unchanged");
        var g2 = New(CardClass.PALADIN); var a = Summon(g2.Player1, Golem); var b = Summon(g2.Player2, Golem);
        var lord = (Minion)Summon(g2.Player1, "SCH_526");
        RoundTrip(g2, "Lord Barov", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, lord));
            Check(At<Minion>(game, a).Health == 6 && At<Minion>(game, b).Health == 6 && game.Player1.Hero.Health == 30
                && game.Player2.Hero.Health == 30, "Deathrattle: 1 damage to all minions, no hero");
        });
    }

    private static void TidalWave()
    {
        Stats("SCH_535", 8);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 20;
        var mine = Summon(me, Golem); var a = Summon(op, Golem); var b = Summon(op, Golem);
        Play(g, me, "SCH_535");
        Check(mine.Health == 4 && a.Health == 4 && b.Health == 4 && op.Hero.Health == 30, "3 damage to all minions, both sides");
        Check(me.Hero.Health == 10 + 9, "Lifesteal: heals your hero by the 9 dealt");
        var boosted = New(CardClass.SHAMAN); var x = Summon(boosted.Player2, Golem); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "SCH_535");
        Check(x.Health == 3, "spell damage: Azure Drake's +1 makes it 4");
    }

    private static void CuttingClass()
    {
        Stats("SCH_623", 5);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var card = Core2026Proof.Add(me, "SCH_623"); var theirs = Core2026Proof.Add(op, "SCH_623");
        Check(card.Cost == 5, "no weapon: 5");
        Play(g, me, WarAxe);
        Check(card.Cost == 2 && theirs.Cost == 5, "a 3-Attack weapon: (3) less; the opponent's copy not");
        Play(g, me, "DMF_702", Summon(op, Golem));
        Check(me.Hero.AttackDamage == 6 && card.Cost == 2, "the weapon's Attack, not the hero's (+3 this turn from Stormstrike)");
        int deck = me.DeckZone.Count;
        RoundTrip(g, "Cutting Class", game =>
        {
            var p = game.Player1;
            PlayHeld(game, p, At<IPlayable>(game, card));
            Check(p.UsedMana == 2 && p.HandZone.Count == 2 && p.DeckZone.Count == deck - 2, "draws 2 cards");
        });
    }

    private static void VilefiendTrainer()
    {
        Stats("SCH_705", 4, 5, 4);
        var token = Cards.FromId("SCH_705t");
        Check(token.ATK == 1 && token.Health == 1 && token.IsRace(Race.DEMON) && !token.Collectible, "SCH_705t is a 1/1 Demon");
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, Wisp);
        var edge = Core2026Proof.Add(me, "SCH_705");
        Check(PoweredUp.IsMet(edge), "glows at the edge of the hand");
        PlayHeld(g, me, edge);
        Check(me.BoardZone.Count == 3 && me.BoardZone.Count(m => m.Card.Id == "SCH_705t") == 2 && op.BoardZone.Count == 0,
            "Outcast: two 1/1 Demons for you");
        var g2 = New(CardClass.DEMONHUNTER); var me2 = g2.Player1;
        Core2026Proof.Add(me2, Wisp);
        var middle = Core2026Proof.Add(me2, "SCH_705");
        Core2026Proof.Add(me2, Wisp);
        Check(!PoweredUp.IsMet(middle), "no glow in the middle");
        PlayHeld(g2, me2, middle);
        Check(me2.BoardZone.Count == 1, "played from the middle: nothing");
    }

    private static void PlaguedProtodrake()
    {
        Stats("SCH_711", 8, 8, 8);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var left = Summon(me, Wisp); var right = Summon(me, Wisp); var drake = PlayAt(g, me, "SCH_711", 1);
            Check(drake.Card.IsRace(Race.DRAGON), "a Dragon");
            if (seed == 1)
                RoundTrip(g, "Plagued Protodrake", game => Core2026Proof.Kill(game, At<Minion>(game, drake)));
            else
                Core2026Proof.Kill(g, drake);
            var board = me.BoardZone.ToArray();
            Check(board.Length == 3 && board[0] == left && board[2] == right, "Deathrattle: a minion in its place");
            Check(board[1].Card.Cost == 7 && board[1].Card.Type == CardType.MINION && Pooled(board[1].Card) && op.BoardZone.Count == 0,
                "a random 7-Cost minion for you, never a wave card");
            seen.Add(board[1].Card.Id);
        }
        Check(seen.Count > 3, "the minion is random: " + seen.Count + " different ones over 12 seeds");
    }
}
