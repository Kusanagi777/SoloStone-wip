using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B3 (CardSets/Standard/Wave2OutlandCardsGen.cs): Ashes of Outland, Demon Hunter Initiate and the Legacy cards
// of that year, with the hidden Core copies of eight of them. Each card is played in a match and its effect checked: damage and its
// targets, healing, Armor, stats and keywords, summons by id, draws and the card drawn, costs, Discover, triggers on the right side,
// deathrattles, Outcast, the hero's attack, and for a card with a trigger, an aura or a lasting enchantment a clone and snapshot round
// trip. A hidden Core copy is a reprint row of its original (Reprints.ApplyAdded): it shares the original's behaviour and plays the same
// case as the original, under its own id (and CardsWave2Proof.Reprints plays it against the original in the Core reprint scenario).
internal static class CardsWave2B3Proof
{
    private static readonly string[] Batch =
    {
        "BT_100", "BT_101", "BT_124", "BT_131", "BT_142", "BT_160", "BT_202", "BT_205", "BT_212", "BT_213", "BT_233", "BT_235",
        "BT_252", "BT_253", "BT_257", "BT_262", "BT_271", "BT_481", "BT_487", "BT_512", "BT_514", "BT_714", "BT_715", "BT_716",
        "BT_720", "BT_722", "BT_723", "BT_727", "BT_729", "BT_732", "BT_734", "BT_740", "BT_814", "CORE_BT_235", "CORE_BT_271",
        "CORE_BT_514", "CORE_CS3_012", "CORE_CS3_021", "CORE_EX1_194", "CORE_EX1_195", "CORE_TOY_103", "CS3_012", "CS3_021",
        "EX1_194", "EX1_195", "TOY_103",
    };

    [GroupProof("cards-wave2-b3")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B3 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("BT_271", "ICC_834w"), ("BT_487", "DAL_592"), ("TOY_103", "DAL_592"), ("BT_714", "ICC_058"),
            ("BT_727", "AT_026"), ("BT_734", "AT_125"), ("BT_740", "CS2_114") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B3", Batch, new (string, Action)[]
        {
            ("BT_100", SerpentshrinePortal), ("BT_101", VividSpores), ("BT_124", CorsairCache), ("BT_131", YsielWindsinger),
            ("BT_142", ShadowhoofSlayer), ("BT_160", RustswornCultist), ("BT_202", Helboar), ("BT_205", ScrapShot),
            ("BT_212", MokNathalLion), ("BT_213", ScavengersIngenuity), ("BT_233", SwordAndBoard), ("BT_235", () => ChaosNova("BT_235")),
            ("BT_252", Renew), ("BT_253", PsycheSplit), ("BT_257", Apotheosis), ("BT_262", DragonmawSentinel),
            ("BT_271", () => Flamereaper("BT_271")), ("BT_481", Nethrandamus), ("BT_487", HulkingOverfiend), ("BT_512", InnerDemon),
            ("BT_514", () => ImmolationAura("BT_514")), ("BT_714", FrozenShadoweaver), ("BT_715", BonechewerBrawler),
            ("BT_716", BonechewerVanguard), ("BT_720", RuststeedRaider), ("BT_722", GuardianAugmerchant), ("BT_723", RocketAugmerchant),
            ("BT_727", SoulboundAshtongue), ("BT_729", WasteWarden), ("BT_732", ScavengingShivarra), ("BT_734", SupremeAbyssal),
            ("BT_740", SoulCleave), ("BT_814", IllidariFelblade),
            ("CORE_BT_235", () => Copy("CORE_BT_235", "BT_235", ChaosNova)), ("CORE_BT_271", () => Copy("CORE_BT_271", "BT_271", Flamereaper)),
            ("CORE_BT_514", () => Copy("CORE_BT_514", "BT_514", ImmolationAura)),
            ("CORE_CS3_012", () => Copy("CORE_CS3_012", "CS3_012", NordrassilDruid)),
            ("CORE_CS3_021", () => Copy("CORE_CS3_021", "CS3_021", EnslavedFelLord)),
            ("CORE_EX1_194", () => Copy("CORE_EX1_194", "EX1_194", PowerInfusion)),
            ("CORE_EX1_195", () => Copy("CORE_EX1_195", "EX1_195", KulTiranChaplain)),
            ("CORE_TOY_103", () => Copy("CORE_TOY_103", "TOY_103", WarsongGrunt)),
            ("CS3_012", () => NordrassilDruid("CS3_012")), ("CS3_021", () => EnslavedFelLord("CS3_021")),
            ("EX1_194", () => PowerInfusion("EX1_194")), ("EX1_195", () => KulTiranChaplain("EX1_195")), ("TOY_103", () => WarsongGrunt("TOY_103")),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword
    private const string Golem = "CS2_186"; // 7/7
    private const string Wisp = "CS2_231"; // 1/1
    private const string Crocolisk = "CS2_120"; // 2/3 Beast
    private const string Raider = "CS2_168"; // 2/1 Murloc
    private const string AzureDrake = "EX1_284"; // 4/5 Dragon (37.0 rebalance; was 4/4)
    private const string HarvestGolem = "EX1_556"; // 2/3, Deathrattle: a 2/1 skele21
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // a 4-Cost spell
    private const string Doomsayer = "NEW1_021"; // 0/7
    private const string Smite = "VAN_CS1_130"; // B1: 2 damage to any character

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

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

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

    private static void SerpentshrinePortal()
    {
        Stats("BT_100", 3);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1; var op = g.Player2;
            var enemy = Summon(op, Golem);
            Play(g, me, "BT_100", enemy);
            Check(enemy.Health == 4, "3 damage to the target");
            Check(me.BoardZone.Count == 1 && me.BoardZone[0].Card.Cost == 3 && me.BoardZone[0].Card.Type == CardType.MINION
                && !AddedCards.Contains(me.BoardZone[0].Card.Id), "summons a random 3-Cost minion, never a wave card");
            Check(me.OverloadOwed == 1, "Overload: (1)");
            seen.Add(me.BoardZone[0].Card.Id);
        }
        Check(seen.Count > 3, "the minion is random: " + seen.Count + " different ones over 12 seeds");
        var face = New(CardClass.SHAMAN); Play(face, face.Player1, "BT_100", face.Player2.Hero);
        Check(face.Player2.Hero.Health == 27, "any target: a hero too");
        var boosted = New(CardClass.SHAMAN); Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "BT_100", boosted.Player2.Hero);
        Check(boosted.Player2.Hero.Health == 26, "spell damage: Azure Drake's +1 makes it 4");
    }

    private static void VividSpores()
    {
        Stats("BT_101", 4);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var croc = Summon(me, Crocolisk); var enemy = Summon(op, Yeti);
        Play(g, me, "BT_101");
        Check(Has(yeti, "BT_101e") && Has(croc, "BT_101e")
            && !Has(enemy, "BT_101e"), "your minions get the Deathrattle; the enemy's do not");
        RoundTrip(g, "Vivid Spores", game =>
        {
            var p = game.Player1; var o = game.Player2;
            var y = At<Minion>(game, yeti); y.Damage = 3;
            Core2026Proof.Kill(game, y);
            Core2026Proof.Kill(game, At<Minion>(game, enemy));
            var back = p.BoardZone.Where(m => m.Card.Id == Yeti).ToArray();
            Check(back.Length == 1 && back[0].Id != y.Id && back[0].Health == 5 && !Has(back[0], "BT_101e"),
                "Deathrattle: the Yeti is resummoned, a fresh 4/5 without the Deathrattle");
            Check(o.BoardZone.Count == 0, "the enemy's minion stays dead");
        });
    }

    private static void CorsairCache()
    {
        Stats("BT_124", 2);
        var g = WithDeck(CardClass.WARRIOR, WarAxe); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "BT_124");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == WarAxe && me.DeckZone.Count == deck - 1, "draws the weapon from the deck");
        var axe = me.HandZone[0];
        Check(Has(axe, "BT_124e"), "the drawn weapon has BT_124e");
        RoundTrip(g, "Corsair Cache", game =>
        {
            var p = game.Player1;
            PlayHeld(game, p, At<IPlayable>(game, axe));
            Check(p.Hero.Weapon?.Card.Id == WarAxe && p.Hero.Weapon.AttackDamage == 4 && p.Hero.Weapon.Durability == 3,
                "equipped: a 4/3 (the 3/2 with +1/+1)");
        });
        var none = New(CardClass.WARRIOR);
        Play(none, none.Player1, "BT_124");
        Check(none.Player1.HandZone.Count == 0, "no weapon in the deck: nothing drawn");
    }

    private static void YsielWindsinger()
    {
        Stats("BT_131", 9, 5, 5);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var fireball = Core2026Proof.Add(me, Fireball); var golem = Core2026Proof.Add(me, Golem); var theirs = Core2026Proof.Add(op, Fireball);
        Play(g, me, "BT_131");
        g.DeathProcessingAndAuraUpdate();
        Check(fireball.Cost == 1 && golem.Cost == 7 && theirs.Cost == 4, "your spells cost (1); a minion and the opponent's spell do not");
        var later = Core2026Proof.Add(me, "CS2_032");
        g.DeathProcessingAndAuraUpdate();
        Check(later.Cost == 1, "a spell drawn later this turn too (Flamestrike, 7)");
        RoundTrip(g, "Ysiel Windsinger", game =>
        {
            End(game);
            game.DeathProcessingAndAuraUpdate();
            Check(At<IPlayable>(game, fireball).Cost == 4, "this turn only");
        });
    }

    private static void ShadowhoofSlayer()
    {
        Stats("BT_142", 1, 2, 1);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var slayer = (Minion)Play(g, me, "BT_142");
        Check(me.Hero.AttackDamage == 1 && slayer.AttackDamage == 2, "Battlecry: your hero has +1 Attack");
        RoundTrip(g, "Shadowhoof Slayer", game =>
        {
            HeroAttack(game, game.Player1, game.Player2.Hero);
            Check(game.Player2.Hero.Health == 29, "the hero attacks for 1");
            End(game);
            Check(game.Player1.Hero.AttackDamage == 0, "this turn only");
        });
    }

    private static void RustswornCultist()
    {
        Stats("BT_160", 4, 3, 3);
        Stats("BT_160t", 1, 1, 1);
        Check(Cards.FromId("BT_160t").IsRace(Race.DEMON), "the token is a Demon");
        var g = New(); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var croc = Summon(me, Crocolisk); var enemy = Summon(op, Yeti);
        var cultist = (Minion)Play(g, me, "BT_160");
        Check(Has(yeti, "BT_160e") && !Has(cultist, "BT_160e")
            && (enemy.AppliedEnchantments?.Count ?? 0) == 0, "your other minions get the Deathrattle; not the Cultist, not the enemy");
        RoundTrip(g, "Rustsworn Cultist", game =>
        {
            var p = game.Player1; var o = game.Player2;
            int slot = At<Minion>(game, yeti).ZonePosition;
            Core2026Proof.Kill(game, At<Minion>(game, yeti));
            Check(p.BoardZone[slot].Card.Id == "BT_160t" && p.BoardZone[slot + 1].Card.Id == Crocolisk,
                "Deathrattle: a 1/1 Demon where the Yeti was (DAL_710e's side), left of the Crocolisk: " + string.Join(",", p.BoardZone.Select(m => m.Card.Id)));
            Core2026Proof.Kill(game, At<Minion>(game, enemy));
            Core2026Proof.Kill(game, At<Minion>(game, cultist));
            Check(p.BoardZone.Count == 2 && p.BoardZone.Count(m => m.Card.Id == "BT_160t") == 1 && o.BoardZone.Count == 0,
                "the enemy's minion and the Cultist leave nothing");
        });
    }

    private static void Helboar()
    {
        Stats("BT_202", 1, 2, 1);
        var g = New(CardClass.HUNTER); var me = g.Player1;
        var croc = Core2026Proof.Add(me, Crocolisk); var yeti = Core2026Proof.Add(me, Yeti);
        var boar = Summon(me, "BT_202");
        RoundTrip(g, "Helboar", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, boar));
            var c = At<Minion>(game, croc); var y = At<Minion>(game, yeti);
            Check(c.AttackDamage == 3 && c.Health == 4 && y.AttackDamage == 4 && y.Health == 5, "Deathrattle: +1/+1 to the Beast in hand, not the Yeti");
        });
        for (int seed = 2; seed <= 6; seed++)
        {
            var other = New(CardClass.HUNTER, seed); var p = other.Player1;
            var beast = (Minion)Core2026Proof.Add(p, Crocolisk); var plain = (Minion)Core2026Proof.Add(p, Yeti);
            Core2026Proof.Kill(other, Summon(p, "BT_202"));
            Check(beast.Health == 4 && plain.Health == 5, "a Beast every time (seed " + seed + ")");
        }
        var none = New(CardClass.HUNTER); var held = (Minion)Core2026Proof.Add(none.Player1, Yeti);
        Core2026Proof.Kill(none, Summon(none.Player1, "BT_202"));
        Check(held.Health == 5, "no Beast in hand: nothing");
    }

    private static void ScrapShot()
    {
        Stats("BT_205", 4);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var croc = (Minion)Core2026Proof.Add(me, Crocolisk); var yeti = (Minion)Core2026Proof.Add(me, Yeti);
        Play(g, me, "BT_205", op.Hero);
        Check(op.Hero.Health == 27, "3 damage");
        Check(croc.AttackDamage == 5 && croc.Health == 6 && yeti.AttackDamage == 4, "+3/+3 to the Beast in hand");
        var enemy = Summon(op, Golem);
        Play(g, me, "BT_205", enemy);
        Check(enemy.Health == 4, "a minion target too");
        Summon(me, AzureDrake);
        Play(g, me, "BT_205", op.Hero);
        Check(op.Hero.Health == 23, "spell damage: Azure Drake's +1 makes it 4");
    }

    private static void MokNathalLion()
    {
        Stats("BT_212", 4, 5, 2);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var golem = Summon(me, HarvestGolem); var plain = Summon(me, Yeti); var enemyGolem = Summon(op, HarvestGolem);
        var lion = Core2026Proof.Add(me, "BT_212");
        Check(!CanTarget(me, lion, plain) && !CanTarget(me, lion, enemyGolem), "a friendly Deathrattle minion only");
        PlayHeld(g, me, lion, golem);
        var minion = (Minion)lion;
        Check(minion.IsRush && CanAttack(me, minion, enemyGolem) && !CanAttack(me, minion, op.Hero), "Rush");
        RoundTrip(g, "Mok'Nathal Lion", game =>
        {
            var p = game.Player1;
            Core2026Proof.Kill(game, At<Minion>(game, lion));
            Check(p.BoardZone.Count(m => m.Card.Id == "skele21") == 1 && p.BoardZone.Count(m => m.Card.Id == HarvestGolem) == 1,
                "Deathrattle copied: the Lion's death summons the Harvest Golem's Damaged Golem");
        });
    }

    private static void ScavengersIngenuity()
    {
        Stats("BT_213", 2);
        var g = WithDeck(CardClass.HUNTER, Crocolisk); var me = g.Player1;
        int deck = me.DeckZone.Count;
        Play(g, me, "BT_213");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == Crocolisk && me.DeckZone.Count == deck - 1, "draws the Beast");
        var croc = (Minion)me.HandZone[0];
        Check(croc.AttackDamage == 5 && croc.Health == 6, "+3/+3 (TRL_244: double Health)");
        var none = New(CardClass.HUNTER);
        Play(none, none.Player1, "BT_213");
        Check(none.Player1.HandZone.Count == 0, "no Beast in the deck: nothing drawn");
    }

    private static void SwordAndBoard()
    {
        Stats("BT_233", 1);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "BT_233");
        Check(!CanTarget(me, card, op.Hero) && CanTarget(me, card, mine), "a minion of either side, never a hero");
        PlayHeld(g, me, card, enemy);
        Check(enemy.Health == 3 && me.Hero.Armor == 2, "2 damage and 2 Armor");
        Summon(me, AzureDrake);
        Play(g, me, "BT_233", mine);
        Check(mine.Health == 2 && me.Hero.Armor == 4, "a friendly minion; spell damage: Azure Drake's +1 makes it 3, the Armor stays 2");
    }

    private static void ChaosNova(string id)
    {
        Stats(id, 5);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Golem); var enemy = Summon(op, Golem); var wisp = Summon(op, Wisp);
        Play(g, me, id);
        Check(mine.Health == 3 && enemy.Health == 3 && Dead(op, wisp) && me.Hero.Health == 30 && op.Hero.Health == 30,
            "4 damage to every minion, no hero");
        var boosted = New(CardClass.DEMONHUNTER); var drake = Summon(boosted.Player1, AzureDrake); var golem = Summon(boosted.Player2, Golem);
        Play(boosted, boosted.Player1, id);
        Check(golem.Health == 2 && Dead(boosted.Player1, drake), "spell damage: Azure Drake's +1 makes it 5");
    }

    private static void Renew()
    {
        Stats("BT_252", 1);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        me.Hero.Damage = 10;
        Play(g, me, "BT_252", me.Hero);
        Check(me.Hero.Health == 23, "restores 3 Health");
        Check(me.Choice != null && me.Choice.Choices.Count == 3 && me.Choice.Choices.All(id => g.IdEntityDic[id].Card.Type == CardType.SPELL),
            "Discover: three spells");
        int pick = me.Choice.Choices[0];
        string picked = g.IdEntityDic[pick].Card.Id;
        Check(g.Process(ChooseTask.Pick(me, pick)), "pick accepted");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == picked, "the picked spell is in hand");
    }

    private static void PsycheSplit()
    {
        Stats("BT_253", 5);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        enemy.Damage = 1;
        Play(g, me, "BT_253", enemy);
        Check(enemy.AttackDamage == 5 && enemy.Health == 6, "+1/+2 to an enemy minion");
        Check(me.BoardZone.Count == 1 && me.BoardZone[0].Card.Id == Yeti && me.BoardZone[0].AttackDamage == 5 && me.BoardZone[0].Health == 6
            && op.BoardZone.Count == 1, "a copy of it, buffed, for the caster (Schism copies a friendly minion only)");
        var g2 = New(CardClass.PRIEST); var mine = Summon(g2.Player1, Crocolisk);
        Play(g2, g2.Player1, "BT_253", mine);
        Check(g2.Player1.BoardZone.Count == 2 && g2.Player1.BoardZone.All(m => m.Card.Id == Crocolisk && m.AttackDamage == 3 && m.Health == 5),
            "a friendly minion: two 3/5 Crocolisks");
        RoundTrip(g2, "Psyche Split", game =>
        {
            End(game);
            Check(game.Player1.BoardZone.All(m => m.AttackDamage == 3 && m.Health == 5), "both keep +1/+2");
        });
    }

    private static void Apotheosis()
    {
        Stats("BT_257", 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti);
        me.Hero.Damage = 10;
        Play(g, me, "BT_257", yeti);
        Check(yeti.AttackDamage == 6 && yeti.Health == 8 && yeti.HasLifeSteal, "+2/+3 and Lifesteal");
        RoundTrip(g, "Apotheosis", game =>
        {
            Core2026Proof.Attack(game, At<Minion>(game, yeti), game.Player2.Hero);
            Check(game.Player2.Hero.Health == 24 && game.Player1.Hero.Health == 26, "Lifesteal: 6 damage heals 6");
        });
        var g2 = New(CardClass.PRIEST); var enemy = Summon(g2.Player2, Yeti);
        Play(g2, g2.Player1, "BT_257", enemy);
        Check(enemy.AttackDamage == 6 && enemy.HasLifeSteal, "any minion, an enemy one too");
    }

    private static void DragonmawSentinel()
    {
        Stats("BT_262", 2, 1, 4);
        var g = New(CardClass.PRIEST); var me = g.Player1;
        var held = Core2026Proof.Add(me, "BT_262");
        Check(!PoweredUp.IsMet(held), "no glow without a Dragon");
        PlayHeld(g, me, held);
        var plain = (Minion)held;
        Check(plain.AttackDamage == 1 && !plain.HasLifeSteal, "no Dragon in hand: a 1/4");
        var g2 = New(CardClass.PRIEST); var me2 = g2.Player1;
        Core2026Proof.Add(me2, AzureDrake);
        var glowing = Core2026Proof.Add(me2, "BT_262");
        Check(PoweredUp.IsMet(glowing), "glows while you hold a Dragon");
        PlayHeld(g2, me2, glowing);
        var buffed = (Minion)glowing;
        Check(buffed.AttackDamage == 2 && buffed.Health == 4 && buffed.HasLifeSteal, "holding a Dragon: +1 Attack and Lifesteal");
        RoundTrip(g2, "Dragonmaw Sentinel", game =>
        {
            game.Player1.Hero.Damage = 5;
            Core2026Proof.Attack(game, At<Minion>(game, glowing), game.Player2.Hero);
            Check(game.Player2.Hero.Health == 28 && game.Player1.Hero.Health == 27, "Lifesteal on the attack");
        });
    }

    private static void Flamereaper(string id)
    {
        Stats(id, 7, 5, 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var left = Summon(op, Golem); var middle = Summon(op, Golem); var right = Summon(op, Golem); var far = Summon(op, Golem);
        Play(g, me, id);
        Check(me.Hero.Weapon?.Card.Id == id && me.Hero.Weapon.AttackDamage == 5 && me.Hero.Weapon.Durability == 3, "a 5/3 weapon");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            HeroAttack(game, p, At<Minion>(game, middle));
            Check(At<Minion>(game, middle).Health == 2 && At<Minion>(game, left).Health == 2 && At<Minion>(game, right).Health == 2
                && At<Minion>(game, far).Health == 7, "the target and the minions next to it take 5; the far one nothing");
            Check(p.Hero.Health == 23 && p.Hero.Weapon.Durability == 2, "the hero takes the target's 7; 1 Durability lost");
        });
        var face = New(CardClass.DEMONHUNTER); var guard = Summon(face.Player2, Golem);
        Play(face, face.Player1, id);
        HeroAttack(face, face.Player1, face.Player2.Hero);
        Check(face.Player2.Hero.Health == 25 && guard.Health == 7, "attacking the hero: no minion hit");
    }

    private static void Nethrandamus()
    {
        Stats("BT_481", 9, 8, 8);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var held = Core2026Proof.Add(me, "BT_481");
        Check(held[GameTag.TAG_SCRIPT_DATA_NUM_1] == 0, "starts at 0");
        Core2026Proof.Kill(g, Summon(me, Wisp));
        Core2026Proof.Kill(g, Summon(op, Wisp));
        Check(held[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1, "a friendly minion's death upgrades it by 1; an enemy's does not");
        RoundTrip(g, "Nethrandamus", game =>
        {
            var p = game.Player1;
            Core2026Proof.Kill(game, Summon(p, Wisp));
            Core2026Proof.Kill(game, Summon(p, Wisp));
            var h = At<IPlayable>(game, held);
            Check(h[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3, "3 deaths: 3");
            PlayHeld(game, p, h);
            var summoned = p.BoardZone.Where(m => m.Id != h.Id).ToArray();
            Check(summoned.Length == 2 && summoned.All(m => m.Card.Cost == 3 && !AddedCards.Contains(m.Card.Id)), "Battlecry: two random 3-Cost minions");
        });
        var zero = New(CardClass.DEMONHUNTER);
        Play(zero, zero.Player1, "BT_481");
        Check(zero.Player1.BoardZone.Count == 3 && zero.Player1.BoardZone.Where(m => m.Card.Id != "BT_481").All(m => m.Card.Cost == 0),
            "no death yet: two 0-Cost minions");
        var capped = New(CardClass.DEMONHUNTER);
        var big = Core2026Proof.Add(capped.Player1, "BT_481");
        big[GameTag.TAG_SCRIPT_DATA_NUM_1] = 14;
        PlayHeld(capped, capped.Player1, big);
        Check(capped.Player1.BoardZone.Count == 3 && capped.Player1.BoardZone.Where(m => m.Id != big.Id).All(m => m.Card.Cost == 10),
            "at most 10-Cost minions");
    }

    private static void HulkingOverfiend()
    {
        Stats("BT_487", 8, 5, 10);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var small = Summon(op, Yeti); var big = Summon(op, Doomsayer); var other = Summon(op, Golem);
        var fiend = (Minion)Play(g, me, "BT_487");
        Check(fiend.IsRush && !CanAttack(me, fiend, op.Hero) && CanAttack(me, fiend, small), "Rush");
        RoundTrip(g, "Hulking Overfiend", game =>
        {
            var p = game.Player1; var f = At<Minion>(game, fiend);
            Core2026Proof.Attack(game, f, At<Minion>(game, small));
            Check(Dead(game.Player2, At<Minion>(game, small)) && CanAttack(p, f, At<Minion>(game, big)), "killed a minion: may attack again");
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == f.Id && t.Target?.Id == big.Id);
            Check(game.Process(task), "second attack accepted");
            Check(At<Minion>(game, big).Health == 2 && f.Health == 6 && !CanAttack(p, f, At<Minion>(game, other)), "the minion survived: no third attack");
        });
    }

    private static void WarsongGrunt(string id)
    {
        Stats(id, 5, 3, 6);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var wisp = Summon(op, Wisp); var yeti = Summon(op, Yeti); var other = Summon(op, Yeti);
        var grunt = (Minion)Play(g, me, id);
        Check(grunt.IsRush && !CanAttack(me, grunt, op.Hero) && CanAttack(me, grunt, wisp), "Rush");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1; var m = At<Minion>(game, grunt);
            Core2026Proof.Attack(game, m, At<Minion>(game, wisp));
            Check(CanAttack(p, m, At<Minion>(game, yeti)), "killed a minion: may attack again");
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == m.Id && t.Target?.Id == yeti.Id);
            Check(game.Process(task), "second attack accepted");
            Check(At<Minion>(game, yeti).Health == 2 && !CanAttack(p, m, At<Minion>(game, other)), "the minion survived: no third attack");
        });
    }

    private static void InnerDemon()
    {
        Stats("BT_512", 8);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1;
        Play(g, me, "BT_512");
        Check(me.Hero.AttackDamage == 8, "your hero has +8 Attack");
        RoundTrip(g, "Inner Demon", game =>
        {
            HeroAttack(game, game.Player1, game.Player2.Hero);
            Check(game.Player2.Hero.Health == 22, "the hero attacks for 8");
            End(game);
            Check(game.Player1.Hero.AttackDamage == 0, "this turn only");
        });
    }

    private static void ImmolationAura(string id)
    {
        Stats(id, 2);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Golem); var enemy = Summon(op, Yeti); var wisp = Summon(op, Wisp); var brawler = Summon(op, "BT_715");
        Play(g, me, id);
        Check(mine.Health == 5 && enemy.Health == 3 && Dead(op, wisp) && op.Hero.Health == 30 && me.Hero.Health == 30,
            "1 damage to every minion, twice; no hero");
        Check(brawler.AttackDamage == 6, "two damage events: Bonechewer Brawler gains +2 Attack twice");
        var boosted = New(CardClass.DEMONHUNTER); var drake = Summon(boosted.Player1, AzureDrake); var golem = Summon(boosted.Player2, Golem);
        Play(boosted, boosted.Player1, id);
        Check(golem.Health == 3 && drake.Health == 1, "spell damage: Azure Drake's +1 makes each hit 2");
    }

    private static void FrozenShadoweaver()
    {
        Stats("BT_714", 3, 4, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, "BT_714");
        Check(!CanTarget(me, card, mine) && !CanTarget(me, card, me.Hero) && CanTarget(me, card, op.Hero), "an enemy only, a hero too");
        PlayHeld(g, me, card, enemy);
        Check(enemy.IsFrozen, "Battlecry: Freeze");
    }

    private static void BonechewerBrawler()
    {
        Stats("BT_715", 2, 2, 3);
        var g = New(); var me = g.Player1;
        var brawler = (Minion)Play(g, me, "BT_715");
        Check(brawler.HasTaunt, "Taunt");
        RoundTrip(g, "Bonechewer Brawler", game =>
        {
            var b = At<Minion>(game, brawler);
            Play(game, game.Player1, Smite, Summon(game.Player1, Golem));
            Check(b.AttackDamage == 2, "another friendly minion took damage: no Attack");
            Play(game, game.Player1, Smite, b);
            Check(b.AttackDamage == 4 && b.Health == 1, "took damage: +2 Attack");
        });
    }

    private static void BonechewerVanguard()
    {
        Stats("BT_716", 7, 4, 10);
        var g = New(); var me = g.Player1;
        var vanguard = (Minion)Play(g, me, "BT_716");
        Check(vanguard.HasTaunt, "Taunt");
        RoundTrip(g, "Bonechewer Vanguard", game =>
        {
            var v = At<Minion>(game, vanguard);
            Play(game, game.Player1, Smite, Summon(game.Player1, Golem));
            Check(v.AttackDamage == 4, "another friendly minion took damage: no Attack");
            Play(game, game.Player1, Smite, v);
            Play(game, game.Player1, Smite, v);
            Check(v.AttackDamage == 8 && v.Health == 6, "took damage twice: +2 Attack each time");
        });
    }

    private static void RuststeedRaider()
    {
        Stats("BT_720", 5, 1, 8);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        var raider = (Minion)Play(g, me, "BT_720");
        Check(raider.AttackDamage == 5 && raider.HasTaunt && raider.IsRush && CanAttack(me, raider, enemy) && !CanAttack(me, raider, op.Hero),
            "Battlecry: +4 Attack; Taunt and Rush");
        RoundTrip(g, "Ruststeed Raider", game =>
        {
            End(game);
            Check(At<Minion>(game, raider).AttackDamage == 1, "this turn only");
        });
    }

    private static void GuardianAugmerchant()
    {
        Stats("BT_722", 1, 2, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "BT_722");
        Check(!CanTarget(me, card, op.Hero) && CanTarget(me, card, mine), "a minion of either side");
        PlayHeld(g, me, card, enemy);
        Check(enemy.Health == 4 && enemy.HasDivineShield, "1 damage, then Divine Shield");
    }

    private static void RocketAugmerchant()
    {
        Stats("BT_723", 1, 2, 1);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        var card = Core2026Proof.Add(me, "BT_723");
        Check(!CanTarget(me, card, op.Hero) && CanTarget(me, card, enemy), "a minion of either side, never a hero");
        PlayHeld(g, me, card, mine);
        Check(mine.Health == 4 && mine.IsRush, "1 damage, then Rush");
        Check(!CanAttack(me, mine, op.Hero) && CanAttack(me, mine, enemy), "a minion summoned this turn may attack minions");
    }

    private static void SoulboundAshtongue()
    {
        Stats("BT_727", 1, 1, 4);
        var g = New(); var me = g.Player1;
        var ashtongue = (Minion)Play(g, me, "BT_727");
        RoundTrip(g, "Soulbound Ashtongue", game =>
        {
            var a = At<Minion>(game, ashtongue);
            Play(game, game.Player1, Smite, a);
            Check(a.Health == 2 && game.Player1.Hero.Health == 28, "took 2: your hero takes 2 too");
        });
    }

    private static void WasteWarden()
    {
        Stats("BT_729", 5, 3, 3);
        var g = New(); var me = g.Player1; var op = g.Player2;
        var drake = Summon(op, AzureDrake); var otherDrake = Summon(me, AzureDrake); var yeti = Summon(op, Yeti); var mine = Summon(me, Yeti);
        Play(g, me, "BT_729", drake);
        Check(drake.Health == 2 && otherDrake.Health == 2 && yeti.Health == 5 && mine.Health == 5,
            "3 to the Dragon and every other Dragon, of both sides; not the others");
        Check(me.CurrentSpellPower == 1 && drake.Health == 2, "not spell damage (Azure Drake's Spell Damage +1 adds nothing)");
        var g2 = New(); var plain = Summon(g2.Player2, Yeti); var plain2 = Summon(g2.Player2, Golem);
        Play(g2, g2.Player1, "BT_729", plain);
        Check(plain.Health == 2 && plain2.Health == 7, "a minion without a type: that minion only");
    }

    private static void ScavengingShivarra()
    {
        Stats("BT_732", 6, 6, 3);
        var spread = new HashSet<string>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var a = Summon(me, Golem); var b = Summon(op, Golem); var c = Summon(op, Golem);
            var shivarra = (Minion)Play(g, me, "BT_732");
            int dealt = 21 - a.Health - b.Health - c.Health;
            Check(dealt == 6 && shivarra.Health == 3 && me.Hero.Health == 30 && op.Hero.Health == 30,
                "6 damage split among the other minions; never itself or a hero");
            spread.Add(a.Health + "/" + b.Health + "/" + c.Health);
        }
        Check(spread.Count > 2, "the split is random: " + spread.Count + " splits over 8 seeds");
    }

    private static void SupremeAbyssal()
    {
        Stats("BT_734", 8, 12, 12);
        Check(Cards.FromId("BT_734")[GameTag.CANNOT_ATTACK_HEROES] == 0, "the row has no CANNOT_ATTACK_HEROES: the trigger sets it");
        var summoned = New(); var other = Summon(summoned.Player1, "BT_734"); End(summoned); End(summoned);
        Check(!CanAttack(summoned.Player1, other, summoned.Player2.Hero), "summoned, not played: can't attack heroes either");
        var g = New(); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti);
        var abyssal = (Minion)Play(g, me, "BT_734");
        End(g); End(g);
        RoundTrip(g, "Supreme Abyssal", game =>
        {
            var p = game.Player1; var a = At<Minion>(game, abyssal);
            Check(!CanAttack(p, a, game.Player2.Hero) && CanAttack(p, a, At<Minion>(game, enemy)), "can't attack heroes; can attack a minion");
            Core2026Proof.Attack(game, a, At<Minion>(game, enemy));
            Check(Dead(game.Player2, At<Minion>(game, enemy)) && a.Health == 8, "attacks the minion");
        });
    }

    private static void SoulCleave()
    {
        Stats("BT_740", 3);
        var empty = New(CardClass.DEMONHUNTER);
        var none = Core2026Proof.Add(empty.Player1, "BT_740");
        Check(!empty.Player1.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == none.Id),
            "needs an enemy minion to be played");
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.DEMONHUNTER, seed); var me = g.Player1; var op = g.Player2;
            var mine = Summon(me, Yeti); var a = Summon(op, Yeti); var b = Summon(op, Yeti); var c = Summon(op, Yeti);
            me.Hero.Damage = 10;
            Play(g, me, "BT_740");
            Check(new[] { a, b, c }.Count(m => m.Health == 3) == 2 && new[] { a, b, c }.Count(m => m.Health == 5) == 1 && mine.Health == 5,
                "2 damage to two random enemy minions");
            Check(me.Hero.Health == 24, "Lifesteal: 4 damage heals 4");
        }
    }

    private static void IllidariFelblade()
    {
        Stats("BT_814", 4, 5, 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, Wisp);
        var edge = Core2026Proof.Add(me, "BT_814");
        Check(PoweredUp.IsMet(edge), "glows at the edge of the hand");
        PlayHeld(g, me, edge);
        var blade = (Minion)edge;
        Check(blade.IsImmune && blade.IsRush, "Outcast: Immune this turn; Rush");
        var enemy = Summon(op, Golem);
        RoundTrip(g, "Illidari Felblade", game =>
        {
            var b = At<Minion>(game, blade);
            Core2026Proof.Attack(game, b, At<Minion>(game, enemy));
            Check(b.Health == 3 && At<Minion>(game, enemy).Health == 2, "Immune: takes no damage attacking");
            End(game);
            Check(!b.IsImmune, "this turn only");
        });
        var g2 = New(CardClass.DEMONHUNTER); var me2 = g2.Player1;
        Core2026Proof.Add(me2, Wisp);
        var middle = Core2026Proof.Add(me2, "BT_814");
        Core2026Proof.Add(me2, Wisp);
        Check(!PoweredUp.IsMet(middle), "no glow in the middle");
        PlayHeld(g2, me2, middle);
        Check(!((Minion)middle).IsImmune, "played from the middle: not Immune");
    }

    private static void NordrassilDruid(string id)
    {
        Stats(id, 4, 3, 5);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var fireball = Core2026Proof.Add(me, Fireball); var golem = Core2026Proof.Add(me, Golem); var theirs = Core2026Proof.Add(op, Fireball);
        Play(g, me, id);
        g.DeathProcessingAndAuraUpdate();
        Check(fireball.Cost == 1 && golem.Cost == 7 && theirs.Cost == 4, "your next spell costs (3) less; a minion and the opponent's do not");
        RoundTrip(g, id, game =>
        {
            var p = game.Player1;
            var second = Core2026Proof.Add(p, Fireball);
            PlayHeld(game, p, At<IPlayable>(game, fireball), game.Player2.Hero);
            game.DeathProcessingAndAuraUpdate();
            Check(second.Cost == 4, "only the next spell");
        });
        var g2 = New(CardClass.DRUID); var me2 = g2.Player1;
        var held = Core2026Proof.Add(me2, Fireball);
        Play(g2, me2, id);
        End(g2); End(g2);
        g2.DeathProcessingAndAuraUpdate();
        Check(held.Cost == 4 && !Has(me2, "CS3_012e"), "this turn only: no spell cast, the next turn pays 4");
    }

    private static void EnslavedFelLord(string id)
    {
        Stats(id, 7, 4, 10);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var left = Summon(op, Golem); var middle = Summon(op, Golem); var right = Summon(op, Golem); var far = Summon(op, Golem);
        var lord = (Minion)Play(g, me, id);
        Check(lord.HasTaunt && lord.Card.IsRace(Race.DEMON), "a Demon with Taunt");
        Check(lord.Card[CombatRules.Cleave] == 1, "the engine's cleave rule");
        RoundTrip(g, id, game =>
        {
            var l = At<Minion>(game, lord);
            Core2026Proof.Attack(game, l, At<Minion>(game, middle));
            Check(At<Minion>(game, middle).Health == 3 && At<Minion>(game, left).Health == 3 && At<Minion>(game, right).Health == 3
                && At<Minion>(game, far).Health == 7 && l.Health == 3, "the target and the minions next to it take 4; the far one nothing");
        });
    }

    private static void PowerInfusion(string id)
    {
        Stats(id, 4);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, id);
        Check(!CanTarget(me, card, me.Hero) && CanTarget(me, card, enemy), "a minion of either side");
        PlayHeld(g, me, card, yeti);
        Check(yeti.AttackDamage == 6 && yeti.Health == 11, "+2/+6");
        RoundTrip(g, id, game => Check(At<Minion>(game, yeti).Health == 11, "the buff stays"));
    }

    private static void KulTiranChaplain(string id)
    {
        Stats(id, 2, 2, 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var enemy = Summon(op, Yeti);
        var card = Core2026Proof.Add(me, id);
        Check(!CanTarget(me, card, enemy) && !CanTarget(me, card, me.Hero), "a friendly minion only");
        PlayHeld(g, me, card, yeti);
        Check(yeti.Health == 7 && yeti.AttackDamage == 4, "Battlecry: +2 Health");
        var alone = New(CardClass.PRIEST);
        var minion = (Minion)Play(alone, alone.Player1, id);
        Check(minion.Health == 3, "no friendly minion: played without a target");
    }
}
