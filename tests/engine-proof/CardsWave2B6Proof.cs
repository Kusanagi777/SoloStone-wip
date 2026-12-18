using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B6 (CardSets/Standard/Wave2AlteracCardsGen.cs, Wave2SunkenCityCardsGen.cs, Client/Sets/THE_SUNKEN_CITY/
// Wave2Divers.cs): Fractured in Alterac Valley and Voyage to the Sunken City with their mini-sets, Galakrond's Awakening, and the
// hidden Core copy of one of them. Each card is played in a match and its effect checked: damage and its targets (with Spell Damage
// where the card is a spell, and without it where it is not), split damage and its waves, Freeze, healing, Armor, stats and keywords,
// summons and transformations by id, draws on the right side, discards, copies, costs in hand (both sides, history counts), Combo,
// Discover and its pool, random generation across seeds, Dormant and its awakening, a repeat that lasts the turn, Tradeable,
// deathrattles, triggers on the right side, and for a card with a trigger, an aura, a lasting enchantment or a pending state a clone
// and snapshot round trip. The hidden Core copy is a reprint row of its original (Reprints.ApplyAdded): it plays the original's case
// under its own id (and CardsWave2Proof.Reprints plays it against the original).
internal static class CardsWave2B6Proof
{
    private static readonly string[] Batch =
    {
        "AV_102", "AV_130", "AV_133", "AV_134", "AV_201", "AV_213", "AV_218", "AV_238", "AV_261", "AV_266", "AV_285", "AV_291",
        "AV_298", "AV_308", "AV_309", "AV_325", "AV_335", "AV_704", "CORE_ONY_024", "ONY_007", "ONY_011", "ONY_019", "ONY_024",
        "ONY_025", "ONY_035", "TID_075", "TID_716", "TSC_001", "TSC_002", "TSC_007", "TSC_013", "TSC_647", "TSC_935", "TSC_938",
        "TSC_952", "TSC_960", "TSC_963", "YOD_008", "YOD_016", "YOD_018", "YOD_020", "YOD_043",
    };

    [GroupProof("cards-wave2-b6")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B6 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("AV_238", "UNG_919"), ("TSC_938", "EX1_096"), ("TSC_960", "BOT_224"), ("TSC_963", "CS2_189"),
            ("YOD_016", "EX1_096") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B6", Batch, new (string, Action)[]
        {
            ("AV_102", Popsicooler), ("AV_130", Legionnaire), ("AV_133", IcehoofProtector), ("AV_134", FrostwolfWarmaster),
            ("AV_201", ColdtoothYeti), ("AV_213", VitalitySurge), ("AV_218", MassPolymorph), ("AV_238", Gankster),
            ("AV_261", FlagRunner), ("AV_266", Windchill), ("AV_285", FullBlownEvil), ("AV_291", FrostsaberMatriarch),
            ("AV_298", WildpawGnoll), ("AV_308", GraveDefiler), ("AV_309", PiggybackImp), ("AV_325", UndyingDisciple),
            ("AV_335", RamTamer), ("AV_704", HumongousOwl), ("CORE_ONY_024", () => Copy("CORE_ONY_024", "ONY_024", OnyxianDrake)),
            ("ONY_007", Haleh), ("ONY_011", DontStandInTheFire), ("ONY_019", RaidNegotiator), ("ONY_024", () => OnyxianDrake("ONY_024")),
            ("ONY_025", ShoulderCheck), ("ONY_035", SpawnOfDeathwing), ("TID_075", Shellshot), ("TID_716", TidalRevenant),
            ("TSC_001", NavalMine), ("TSC_002", Pufferfist), ("TSC_007", GangplankDiver), ("TSC_013", SlimescaleDiver),
            ("TSC_647", PelicanDiver), ("TSC_935", SelfishShellfish), ("TSC_938", () => DrawOnDeath("TSC_938", 3, 1, 5, taunt: true)),
            ("TSC_952", HolyMakiRoll), ("TSC_960", TwinFinFinTwin), ("TSC_963", Filletfighter), ("YOD_008", ArcaneAmplifier),
            ("YOD_016", () => DrawOnDeath("YOD_016", 2, 1, 3, taunt: false)), ("YOD_018", Waxmancy), ("YOD_020", ExplosiveEvolution),
            ("YOD_043", Scalelord),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword, cost 4
    private const string Golem = "CS2_186"; // 7/7, cost 7
    private const string Rocketeer = "CS2_213"; // 5/2, cost 6
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast, cost 2
    private const string MurlocRaider = "CS2_168"; // 2/1 Murloc
    private const string Amalgam = "GIL_681"; // 1/2 of every type
    private const string AzureDrake = "EX1_284"; // 4/5 (37.0 rebalance; was 4/4) Dragon, Spell Damage +1, cost 5
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // a Mage spell, cost 4
    private const string ArcaneIntellect = "CS2_023"; // a Mage spell that deals no damage
    private const string Backstab = "CS2_072"; // a Rogue spell, cost 0
    private const string ExplosiveTrap = "EX1_610"; // a Hunter Secret
    private const string EyeBeam = "CORE_BT_801"; // a Fel spell
    private const string PowerOfTheWild = "EX1_160"; // Choose One: your minions +1/+1, or a 3/2 Panther (EX1_160t)
    private const string Blessing = "CS2_087"; // Blessing of Might: +3 Attack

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

    private static bool CanAttack(Controller player, IEntity source, ICharacter target) => player.Options().Any(t =>
        (t.PlayerTaskType == PlayerTaskType.MINION_ATTACK || t.PlayerTaskType == PlayerTaskType.HERO_ATTACK) && t.Source?.Id == source.Id
        && t.Target?.Id == target.Id);

    private static bool CanPlay(Controller player, IPlayable source) =>
        player.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id);

    // A minion attack through the player's own options (not forced): the attack must be legal.
    private static void AttackNow(Game game, Controller player, Minion minion, ICharacter target)
    {
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == minion.Id && t.Target?.Id == target.Id);
        Check(task != null && game.Process(task), "legal attack accepted");
    }

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target?.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

    private static void HeroPower(Game game, Controller player, ICharacter target)
    {
        player.BaseMana = 10; player.UsedMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == target?.Id);
        Check(task != null && game.Process(task), "hero power accepted");
    }

    private static void Pick(Game game, Controller player, int choice) => Check(game.Process(ChooseTask.Pick(player, choice)), "pick accepted");

    private static Card[] Offered(Game game, Controller player) =>
        player.Choice?.Choices.Select(id => game.IdEntityDic[id].Card).ToArray() ?? Array.Empty<Card>();

    // Answers a pending decision (a selector in hand) with this entity.
    private static void Answer(Game game, int entityId)
    {
        var pending = game.GetPendingDecisions().Single();
        var selected = pending.Options.Single(o => o.EntityId == entityId);
        Check(game.TryAnswer(new SabberStoneCore.Model.Decisions.DecisionAnswer(pending.Id, pending.ControllerId, new[] { selected.OptionId }), out var error),
            "answer accepted: " + error);
    }

    private static int Taken(IEnumerable<ICharacter> characters) => characters.Sum(c => c.Damage);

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

    // The hidden Core copy: a reprint row of its original with the original's whole behaviour, and the original's case played as it.
    private static void Copy(string id, string originalId, Action<string> play)
    {
        Card card = Cards.FromId(id), original = Cards.FromId(originalId);
        Check(SabberStoneCore.CardSets.Client.Reprints.ByDbfId.GetValueOrDefault(card.AssetId) == original.AssetId
            && ReferenceEquals(card.Power, original.Power) && card.Identity == original.Identity && card.Name == original.Name
            && card.Cost == original.Cost && card.ATK == original.ATK && card.Health == original.Health
            && card.PlayRequirements.OrderBy(p => p.Key).SequenceEqual(original.PlayRequirements.OrderBy(p => p.Key)),
            id + " reprints " + originalId + " (same card, same numbers, same targeting)");
        play(id);
    }

    // A random card a task made: never a wave card (they are in no pool).
    private static bool Pooled(Card card) => card != null && !AddedCards.Contains(card.Id) && !AddedCards.Wave2Support.Contains(card.Id);

    // ------------------------------------------------------------------------------------------------ Fractured in Alterac Valley

    private static void Popsicooler()
    {
        Stats("AV_102", 3, 3, 3);
        for (int seed = 1; seed <= 6; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var cooler = (Minion)Play(g, me, "AV_102");
            var mine = Summon(me, Yeti);
            var enemies = new[] { Summon(op, Yeti), Summon(op, Yeti), Summon(op, Yeti) };
            Check(cooler.HasDeathrattle && cooler.Card.IsRace(Race.MECHANICAL) && enemies.All(m => !m.IsFrozen), "a Mech with a Deathrattle; nothing on play");
            RoundTrip(g, "Popsicooler", game =>
            {
                Core2026Proof.Kill(game, At<Minion>(game, cooler));
                var frozen = enemies.Select(m => At<Minion>(game, m)).Where(m => m.IsFrozen).ToArray();
                Check(frozen.Length == 2 && !At<Minion>(game, mine).IsFrozen && !game.Player2.Hero.IsFrozen && !game.Player1.Hero.IsFrozen,
                    "Deathrattle: Freeze two random enemy minions (not the hero, not your minion)");
            });
        }
        var few = New(); var only = Summon(few.Player2, Yeti);
        Core2026Proof.Kill(few, (Minion)Play(few, few.Player1, "AV_102"));
        Check(only.IsFrozen && !few.Player2.Hero.IsFrozen, "one enemy minion: it is frozen, the hero is not");
    }

    private static void Legionnaire()
    {
        Stats("AV_130", 6, 9, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var legion = (Minion)Play(g, me, "AV_130");
        var yeti = Core2026Proof.Add(me, Yeti); var fireball = Core2026Proof.Add(me, Fireball); var theirs = Core2026Proof.Add(op, Yeti);
        Check(legion.HasDeathrattle && ((Minion)yeti).AttackDamage == 4, "nothing on play");
        RoundTrip(g, "Legionnaire", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, legion));
            var mine = At<Minion>(game, yeti);
            Check(mine.AttackDamage == 6 && mine.Health == 7 && Has(mine, "AV_130e"), "Deathrattle: your minions in hand get +2/+2");
            Check(!Has(At<IPlayable>(game, fireball), "AV_130e") && At<Minion>(game, theirs).AttackDamage == 4 && At<Minion>(game, theirs).Health == 5,
                "not a spell, not the opponent's hand");
        });
    }

    private static void IcehoofProtector()
    {
        Stats("AV_133", 6, 2, 10);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var ice = (Minion)Play(g, me, "AV_133");
        Check(ice.HasTaunt, "Taunt");
        var a = Summon(op, Crocolisk); var b = Summon(op, Golem); var c = Summon(op, Golem); var mine = Summon(me, Yeti);
        RoundTrip(g, "Icehoof Protector", game =>
        {
            var p = game.Player1; var o = game.Player2;
            Core2026Proof.Attack(game, At<Minion>(game, ice), At<Minion>(game, a));
            Check(At<Minion>(game, a).IsFrozen && At<Minion>(game, a).Damage == 2 && !At<Minion>(game, b).IsFrozen, "the minion it attacked is frozen, no other");
            End(game);
            Core2026Proof.Attack(game, At<Minion>(game, b), At<Minion>(game, ice));
            Check(At<Minion>(game, b).IsFrozen && At<Minion>(game, b).Damage == 2, "a minion that attacks it is damaged by it: frozen");
            Check(!p.Hero.IsFrozen && !At<Minion>(game, mine).IsFrozen, "nothing on your side");
            End(game);
            Core2026Proof.Attack(game, At<Minion>(game, mine), At<Minion>(game, c));
            Check(!At<Minion>(game, c).IsFrozen && At<Minion>(game, c).Damage == 4 && At<Minion>(game, ice).Damage == 9 && !Dead(p, At<Minion>(game, ice)),
                "another friendly minion's damage freezes nothing (with it still on the board)");
        });
        var face = New(); var icy = Summon(face.Player1, "AV_133");
        Core2026Proof.Attack(face, icy, face.Player2.Hero);
        Check(face.Player2.Hero.IsFrozen && face.Player2.Hero.Damage == 2, "a hero it damages is frozen too");
        var shield = New(); var guard = Summon(shield.Player1, "AV_133"); var squire = Summon(shield.Player2, "EX1_008");
        Core2026Proof.Attack(shield, guard, squire);
        Check(!squire.HasDivineShield && !squire.IsFrozen && squire.Damage == 0, "a Divine Shield takes the hit: not damaged, not frozen");
        var plain = New(); var yeti = Summon(plain.Player1, Yeti); var target = Summon(plain.Player2, Yeti);
        Core2026Proof.Attack(plain, yeti, target);
        Check(!target.IsFrozen, "(another minion does not freeze)");
    }

    private static void FrostwolfWarmaster()
    {
        Stats("AV_134", 4, 3, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var warmaster = Core2026Proof.Add(me, "AV_134"); var theirs = Core2026Proof.Add(op, "AV_134");
        Check(warmaster.Cost == 4, "no card played: 4");
        Play(g, me, Wisp);
        Check(warmaster.Cost == 3 && theirs.Cost == 4, "one card played: 3; the opponent's copy is not reduced");
        Play(g, me, Wisp); Play(g, me, ArcaneIntellect);
        Check(warmaster.Cost == 1 && me.HandZone.Count == 3, "three cards played (a spell too): 1");
        RoundTrip(g, "Frostwolf Warmaster", game =>
        {
            End(game);
            Check(At<IPlayable>(game, warmaster).Cost == 4, "a new turn: 4 again");
            Play(game, game.Player2, Wisp);
            Check(At<IPlayable>(game, theirs).Cost == 3 && At<IPlayable>(game, warmaster).Cost == 4, "the opponent's cards count for the opponent's copy only");
        });
    }

    private static void ColdtoothYeti()
    {
        Stats("AV_201", 3, 1, 5);
        var g = New(CardClass.ROGUE); var me = g.Player1;
        var first = (Minion)Play(g, me, "AV_201");
        Check(first.AttackDamage == 1 && !Has(first, "AV_201e"), "first card of the turn: no Combo");
        var second = (Minion)Play(g, me, "AV_201");
        Check(second.AttackDamage == 4 && second.Health == 5 && Has(second, "AV_201e") && first.AttackDamage == 1, "Combo: it gains +3 Attack (only itself)");
        RoundTrip(g, "Coldtooth Yeti", game =>
        {
            End(game); End(game);
            Check(At<Minion>(game, second).AttackDamage == 4, "the Attack is permanent");
        });
    }

    private static void VitalitySurge()
    {
        Stats("AV_213", 2);
        var g = WithDeck(CardClass.PALADIN, Fireball, Rocketeer); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10; op.Hero.Damage = 10;
        int deck = me.DeckZone.Count;
        Play(g, me, "AV_213");
        Check(me.HandZone.Count == 1 && me.HandZone[0].Card.Id == Rocketeer && me.DeckZone.Count == deck - 1, "draws the minion from a deck of spells");
        Check(me.Hero.Damage == 4 && op.Hero.Damage == 10, "restores Health equal to its Cost (6, not its Attack) to your hero, not the enemy's");
        var none = WithDeck(CardClass.PALADIN, Fireball); none.Player1.Hero.Damage = 10;
        Play(none, none.Player1, "AV_213");
        Check(none.Player1.HandZone.Count == 0 && none.Player1.Hero.Damage == 10, "no minion in the deck: no draw, no healing");
        var cheap = New(CardClass.PALADIN); cheap.Player1.Hero.Damage = 10;
        Play(cheap, cheap.Player1, "AV_213");
        Check(cheap.Player1.HandZone.Count == 1 && cheap.Player1.Hero.Damage == 6, "a 4-Cost minion: 4 Health");
    }

    private static void MassPolymorph()
    {
        Stats("AV_218", 7);
        Stats("AV_218t", 1, 1, 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Golem); Summon(me, AzureDrake); Summon(op, Golem); var buffed = Summon(op, Yeti);
        Play(g, me, Blessing, buffed);
        Play(g, me, "AV_218");
        var all = me.BoardZone.Concat(op.BoardZone).ToArray();
        Check(all.Length == 4 && all.All(m => m.Card.Id == "AV_218t" && m.AttackDamage == 1 && m.Health == 1 && m.Card.IsRace(Race.BEAST)),
            "every minion, on both sides, becomes a 1/1 Sheep (a Beast), enchantments gone");
        Check(me.CurrentSpellPower == 0 && me.Hero.Health == 30 && op.Hero.Health == 30, "the heroes stay; the Drake's Spell Damage is gone");
    }

    private static void Gankster()
    {
        Stats("AV_238", 2, 4, 2);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var gankster = (Minion)Play(g, me, "AV_238");
        Check(gankster.HasStealth, "Stealth");
        var own = (Minion)Play(g, me, Wisp);
        Check(gankster.Damage == 0 && own.Damage == 0 && gankster.HasStealth, "your own minion: nothing");
        RoundTrip(g, "Gankster", game =>
        {
            End(game);
            var o = game.Player2; var gk = At<Minion>(game, gankster);
            var wisp = (Minion)Play(game, o, Wisp);
            Check(Dead(o, wisp) && gk.Damage == 1 && !gk.HasStealth, "the opponent plays a minion: it attacks it");
            var yeti = (Minion)Play(game, o, Yeti);
            Check(yeti.Damage == 4 && Dead(game.Player1, gk), "again for the next one (and it dies to the 4/5)");
        });
        var summoned = New(CardClass.ROGUE); var lurker = (Minion)Play(summoned, summoned.Player1, "AV_238");
        End(summoned); var token = Summon(summoned.Player2, Wisp);
        Check(lurker.Damage == 0 && !Dead(summoned.Player2, token), "a summoned (not played) minion: nothing");
    }

    private static void FlagRunner()
    {
        Stats("AV_261", 3, 1, 6);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var runner = (Minion)Play(g, me, "AV_261");
        var a = Summon(me, Wisp); var b = Summon(me, Wisp); var enemy = Summon(op, Wisp);
        RoundTrip(g, "Flag Runner", game =>
        {
            var r = At<Minion>(game, runner);
            Core2026Proof.Kill(game, At<Minion>(game, enemy));
            Check(r.AttackDamage == 1, "an enemy minion dies: nothing");
            Core2026Proof.Kill(game, At<Minion>(game, a));
            Check(r.AttackDamage == 2 && Has(r, "AV_261e"), "a friendly minion dies: +1 Attack");
            Core2026Proof.Kill(game, At<Minion>(game, b));
            Check(r.AttackDamage == 3, "again: +1 more");
            End(game); End(game);
            Check(r.AttackDamage == 3, "permanent");
        });
    }

    private static void Windchill()
    {
        Stats("AV_266", 1);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var enemy = Summon(op, Yeti); var mine = Summon(me, Yeti);
        var chill = Core2026Proof.Add(me, "AV_266");
        Check(CanTarget(me, chill, enemy) && CanTarget(me, chill, mine) && !CanTarget(me, chill, op.Hero) && !CanTarget(me, chill, me.Hero), "a minion");
        int deck = me.DeckZone.Count;
        PlayHeld(g, me, chill, enemy);
        Check(enemy.IsFrozen && !mine.IsFrozen && enemy.Damage == 0, "Freeze the minion");
        Check(me.HandZone.Count == 1 && me.DeckZone.Count == deck - 1 && op.HandZone.Count == 0, "you draw a card");
    }

    private static void FullBlownEvil()
    {
        Stats("AV_285", 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var foes = new[] { Summon(op, Golem), Summon(op, Golem) }; var mine = Summon(me, Golem);
        var evil = Play(g, me, "AV_285");
        Check(Taken(foes) == 5 && mine.Damage == 0 && op.Hero.Damage == 0 && me.Hero.Damage == 0, "5 damage split among the enemy minions only");
        var again = me.HandZone.Single();
        Check(again.Card.Id == "AV_285" && again[GameTag.GHOSTLY] == 1 && again.Id != evil.Id && again.Cost == 3, "repeatable: a Ghostly copy in hand");
        RoundTrip(g, "Full-Blown Evil", game =>
        {
            var p = game.Player1;
            PlayHeld(game, p, At<IPlayable>(game, again));
            Check(Taken(foes.Select(f => At<Minion>(game, f))) == 10 && p.HandZone.Count == 1 && p.HandZone[0][GameTag.GHOSTLY] == 1,
                "the copy deals 5 more, and gives another copy");
            End(game);
            Check(p.HandZone.Count == 0, "this turn only: the copy is gone at the end of the turn");
        });
        var boosted = New(CardClass.WARLOCK); var big = Summon(boosted.Player2, Golem); var other = Summon(boosted.Player2, Golem);
        Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "AV_285");
        Check(big.Damage + other.Damage == 6, "Spell Damage +1: 6");
        var kill = New(CardClass.WARLOCK); var wisps = Enumerable.Range(0, 3).Select(_ => Summon(kill.Player2, Wisp)).ToArray(); var tough = Summon(kill.Player2, Golem);
        Play(kill, kill.Player1, "AV_285");
        Check(tough.Damage == 5 - wisps.Count(w => Dead(kill.Player2, w)) && wisps.All(w => Dead(kill.Player2, w) || w.Damage == 0),
            "a dead minion takes no more hits: the rest go to the others");
        var full = New(CardClass.WARLOCK);
        Summon(full.Player2, Golem);
        var spell = Core2026Proof.Add(full.Player1, "AV_285");
        while (full.Player1.HandZone.Count < 10) Core2026Proof.Add(full.Player1, Wisp);
        PlayHeld(full, full.Player1, spell);
        Check(full.Player1.HandZone.Count == 10 && full.Player1.HandZone.Count(c => c.Card.Id == "AV_285") == 1, "a full hand: the copy takes the space the card left");
    }

    private static void FrostsaberMatriarch()
    {
        Stats("AV_291", 7, 4, 5);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        End(g); Summon(op, Crocolisk); Play(g, op, Crocolisk); End(g);
        Summon(me, Crocolisk);
        Play(g, me, Crocolisk);
        Summon(me, Yeti);
        var matriarch = Core2026Proof.Add(me, "AV_291");
        Check(matriarch.Cost == 5, "two Beasts summoned this game (one played, one summoned), before it was in hand: (2) less; not the Yeti, not the opponent's");
        RoundTrip(g, "Frostsaber Matriarch", game =>
        {
            var p = game.Player1;
            Summon(p, Amalgam);
            game.DeathProcessingAndAuraUpdate();
            Check(At<IPlayable>(game, matriarch).Cost == 4, "a minion of every type is a Beast");
            Core2026Proof.Kill(game, p.BoardZone.First(m => m.Card.Id == Crocolisk));
            game.DeathProcessingAndAuraUpdate();
            Check(At<IPlayable>(game, matriarch).Cost == 4, "a Beast that died still counts");
            End(game); End(game);
            Check(At<IPlayable>(game, matriarch).Cost == 4, "this game, not this turn");
        });
        var played = (Minion)PlayHeldMinion(g, me, matriarch);
        Check(played.HasTaunt && me.UsedMana == 4, "Taunt; played at its reduced Cost");
        var many = New(CardClass.DRUID);
        for (int i = 0; i < 9; i++) { Summon(many.Player1, Crocolisk); Core2026Proof.Kill(many, many.Player1.BoardZone.Last()); }
        Check(Core2026Proof.Add(many.Player1, "AV_291").Cost == 0, "never below 0");
    }

    private static IPlayable PlayHeldMinion(Game game, Controller player, IPlayable source)
    {
        PlayHeld(game, player, source);
        return source;
    }

    private static void WildpawGnoll()
    {
        Stats("AV_298", 6, 3, 5);
        var g = WithDeck(CardClass.ROGUE, Yeti); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, Fireball);
        var gnoll = Core2026Proof.Add(me, "AV_298");
        Check(gnoll.Cost == 5, "a Mage card added to your hand before it: (1) less");
        Core2026Proof.Add(me, Yeti); Core2026Proof.Add(me, Backstab); Core2026Proof.Add(op, Fireball);
        g.DeathProcessingAndAuraUpdate();
        Check(gnoll.Cost == 5, "a neutral card, a Rogue card, and the opponent's Mage card do not count");
        RoundTrip(g, "Wildpaw Gnoll", game =>
        {
            var p = game.Player1;
            Generic.Draw(p);
            game.DeathProcessingAndAuraUpdate();
            Check(At<IPlayable>(game, gnoll).Cost == 5, "a neutral card drawn: no change");
            var top = (IPlayable)SabberStoneCore.Model.Entities.Entity.FromCard(p, Cards.FromId(Fireball));
            p.DeckZone.Add(top);
            Check(Generic.Draw(p) == top && p.HandZone.Contains(top), "(fixture: the Mage card on top of the deck is drawn)");
            game.DeathProcessingAndAuraUpdate();
            Check(At<IPlayable>(game, gnoll).Cost == 4, "a Mage card drawn: (1) less");
            Play(game, p, Fireball, game.Player2.Hero);
            Check(At<IPlayable>(game, gnoll).Cost == 3, "added this game: a card played and gone still counts (and the one just put in hand too)");
        });
        var gnollHeld = (Minion)PlayHeldMinion(g, me, gnoll);
        var foe = Summon(op, Yeti);
        Check(me.UsedMana == 3 && CanAttack(me, gnollHeld, foe) && !CanAttack(me, gnollHeld, op.Hero), "Rush; played at its reduced Cost (3, after the round trip's cards)");
    }

    private static void GraveDefiler()
    {
        Stats("AV_308", 1, 2, 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1;
        var fel = Core2026Proof.Add(me, EyeBeam); var fire = Core2026Proof.Add(me, Fireball); Core2026Proof.Add(me, Yeti);
        Check(fel.Card[GameTag.SPELL_SCHOOL] == 7 && fire.Card[GameTag.SPELL_SCHOOL] != 7, "(fixture: a Fel spell and another spell)");
        Play(g, me, "AV_308");
        Check(me.Choice != null && me.Choice.Choices.SequenceEqual(new[] { fel.Id }), "choose a Fel spell in your hand: only the Fel spell is offered");
        RoundTrip(g, "Grave Defiler", game =>
        {
            Answer(game, fel.Id);
            var hand = game.Player1.HandZone;
            Check(hand.Count == 4 && hand.Count(c => c.Card.Id == EyeBeam) == 2 && hand.Contains(At<IPlayable>(game, fel)), "you get a copy of it; it stays");
        });
        var none = New(CardClass.WARLOCK); Core2026Proof.Add(none.Player1, Fireball);
        Play(none, none.Player1, "AV_308");
        Check(none.Player1.Choice == null && none.Player1.HandZone.Count == 1, "no Fel spell: no choice, nothing");
    }

    private static void PiggybackImp()
    {
        Stats("AV_309", 3, 4, 1);
        Stats("AV_309t", 3, 4, 1);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Summon(me, Wisp); var imp = (Minion)Play(g, me, "AV_309"); Summon(me, Wisp);
        Check(imp.Card.IsRace(Race.DEMON) && imp.HasDeathrattle, "a Demon with a Deathrattle");
        int slot = me.BoardZone.ToList().IndexOf(imp);
        RoundTrip(g, "Piggyback Imp", game =>
        {
            var p = game.Player1;
            Core2026Proof.Kill(game, At<Minion>(game, imp));
            var token = p.BoardZone[slot];
            Check(p.BoardZone.Count == 3 && p.BoardZone.Count(m => m.Card.Id == "AV_309t") == 1 && token.Card.Id == "AV_309t" && token.AttackDamage == 4
                && token.Health == 1 && token.Card.IsRace(Race.DEMON) && !token.HasDeathrattle && game.Player2.BoardZone.Count == 0,
                "Deathrattle: a 4/1 Imp (no Deathrattle) in its slot, on your side");
        });
    }

    private static void UndyingDisciple()
    {
        Stats("AV_325", 6, 3, 7);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var disciple = (Minion)Play(g, me, "AV_325");
        var foes = new[] { Summon(op, Yeti), Summon(op, Golem) }; var mine = Summon(me, Yeti);
        Check(disciple.HasTaunt && disciple.Card.IsRace(Race.UNDEAD), "an Undead with Taunt");
        RoundTrip(g, "Undying Disciple", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, disciple));
            Check(foes.All(f => At<Minion>(game, f).Damage == 3) && At<Minion>(game, mine).Damage == 0 && game.Player2.Hero.Damage == 0
                && game.Player1.Hero.Damage == 0, "Deathrattle: its Attack (3, no Spell Damage) to every enemy minion, not the hero, not yours");
        });
        var buffed = New(CardClass.PRIEST);
        var strong = (Minion)Play(buffed, buffed.Player1, "AV_325");
        Play(buffed, buffed.Player1, Blessing, strong);
        var foe = Summon(buffed.Player2, Golem);
        Core2026Proof.Kill(buffed, strong);
        Check(foe.Damage == 6, "its Attack when it died (3 + 3)");
    }

    private static void RamTamer()
    {
        Stats("AV_335", 3, 4, 3);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var plain = (Minion)Play(g, me, "AV_335");
        Check(plain.AttackDamage == 4 && plain.Health == 3 && !plain.HasStealth && !Has(plain, "AV_335e"), "no Secret: nothing");
        End(g); Play(g, op, ExplosiveTrap); End(g);
        var theirs = (Minion)Play(g, me, "AV_335");
        Check(op.SecretZone.Count == 1 && !theirs.HasStealth && theirs.AttackDamage == 4, "the opponent's Secret does not count");
        Play(g, me, ExplosiveTrap);
        var tamer = (Minion)Play(g, me, "AV_335");
        Check(me.SecretZone.Count == 1 && tamer.AttackDamage == 5 && tamer.Health == 4 && tamer.HasStealth && Has(tamer, "AV_335e"),
            "you control a Secret: +1/+1 and Stealth");
        RoundTrip(g, "Ram Tamer", game =>
        {
            End(game); End(game);
            var t = At<Minion>(game, tamer);
            Check(t.AttackDamage == 5 && t.Health == 4 && t.HasStealth, "both last");
        });
    }

    private static void HumongousOwl()
    {
        Stats("AV_704", 7, 8, 4);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            Summon(me, AzureDrake);
            var owl = (Minion)Play(g, me, "AV_704");
            var foe = Summon(op, Golem); var mine = Summon(me, Golem);
            Check(owl.Card.IsRace(Race.BEAST), "a Beast");
            Core2026Proof.Kill(g, owl);
            Check(op.Hero.Damage + foe.Damage == 8 && (op.Hero.Damage == 8 || foe.Damage == 8) && mine.Damage == 0 && me.Hero.Damage == 0,
                "Deathrattle: 8 damage (no Spell Damage) to one random enemy");
            hero |= op.Hero.Damage == 8; minion |= foe.Damage == 8;
        }
        Check(hero && minion, "the enemy hero or an enemy minion, at random");
    }

    private static void OnyxianDrake(string id)
    {
        Stats(id, 4, 4, 5);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        me.Hero.Armor = 5; op.Hero.Armor = 2;
        var foe = Summon(op, Golem); var mine = Summon(me, Yeti);
        Summon(me, AzureDrake);
        var drake = Core2026Proof.Add(me, id);
        Check(CanTarget(me, drake, foe) && !CanTarget(me, drake, mine) && !CanTarget(me, drake, op.Hero) && !CanTarget(me, drake, me.Hero),
            "an enemy minion only");
        PlayHeld(g, me, drake, foe);
        Check(foe.Damage == 5 && me.Hero.Armor == 5 && op.Hero.Armor == 2 && ((Minion)drake).HasTaunt && ((Minion)drake).Card.IsRace(Race.DRAGON),
            "damage equal to your Armor (5, not the enemy's, no Spell Damage); the Armor stays; a Dragon with Taunt");
        var empty = New(CardClass.WARRIOR); empty.Player1.Hero.Armor = 3;
        var alone = Core2026Proof.Add(empty.Player1, id);
        Check(CanPlay(empty.Player1, alone), "no enemy minion: still playable");
        PlayHeld(empty, empty.Player1, alone);
        Check(empty.Player2.Hero.Damage == 0, "no target, nothing hit");
        var none = New(CardClass.WARRIOR); var target = Summon(none.Player2, Yeti);
        Play(none, none.Player1, id, target);
        Check(target.Damage == 0, "no Armor: no damage");
    }

    private static void Haleh()
    {
        Stats("ONY_007", 8, 4, 12);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var haleh = (Minion)Play(g, me, "ONY_007");
        Summon(me, AzureDrake);
        var foes = new[] { Summon(op, Golem), Summon(op, Golem) }; var mine = Summon(me, Golem);
        Check(haleh.Damage == 0 && op.Hero.Damage == 0, "nothing on play");
        RoundTrip(g, "Haleh", game =>
        {
            var p = game.Player1; var o = game.Player2;
            Play(game, p, Yeti);
            Check(o.Hero.Damage == 0 && Taken(foes.Select(f => At<Minion>(game, f))) == 0, "a minion is not a spell");
            Play(game, p, ArcaneIntellect);
            var enemies = foes.Select(f => (ICharacter)At<Minion>(game, f)).Append(o.Hero).ToArray();
            Check(Taken(enemies) == 4 && At<Minion>(game, mine).Damage == 0 && p.Hero.Damage == 0 && At<Minion>(game, haleh).Damage == 0,
                "after you cast a spell: 4 damage (no Spell Damage) split among the enemies only");
            End(game);
            Play(game, o, ArcaneIntellect);
            Check(Taken(enemies) == 4, "the opponent's spell: nothing");
        });
    }

    private static void DontStandInTheFire()
    {
        Stats("ONY_011", 5);
        var g = New(CardClass.SHAMAN); var me = g.Player1; var op = g.Player2;
        var foes = new[] { Summon(op, Golem), Summon(op, Golem) }; var mine = Summon(me, Golem);
        Play(g, me, "ONY_011");
        Check(Taken(foes) == 10 && mine.Damage == 0 && op.Hero.Damage == 0 && me.Hero.Damage == 0, "10 damage split among the enemy minions only");
        Check(me.OverloadOwed == 1, "Overload: (1)");
        var boosted = New(CardClass.SHAMAN); var big = new[] { Summon(boosted.Player2, Golem), Summon(boosted.Player2, Golem) };
        Summon(boosted.Player1, AzureDrake);
        Play(boosted, boosted.Player1, "ONY_011");
        Check(Taken(big) == 11, "Spell Damage +1: 11");
        var kill = New(CardClass.SHAMAN); var weak = Summon(kill.Player2, Yeti); var tough = Summon(kill.Player2, Golem);
        Play(kill, kill.Player1, "ONY_011");
        Check(Dead(kill.Player2, weak) && tough.Damage == 5, "a dead minion takes no more hits: the rest go to the other");
    }

    private static void RaidNegotiator()
    {
        Stats("ONY_019", 4, 3, 4);
        for (int seed = 1; seed <= 5; seed++)
        {
            var g = New(CardClass.DRUID, seed); var me = g.Player1;
            Play(g, me, "ONY_019");
            var offered = Offered(g, me);
            Check(offered.Length == 3 && offered.All(c => c[GameTag.CHOOSE_ONE] == 1 && CardClassRules.IsAllowedInDeck(c, CardClass.DRUID))
                && offered.All(Pooled) && offered.Select(c => c.Id).Distinct().Count() == 3, "Discover: three Choose One cards a Druid deck may hold");
            int picked = me.Choice.Choices[1];
            var others = me.Choice.Choices.Where(id => id != picked).ToArray();
            if (seed == 1)
            {
                RoundTrip(g, "Raid Negotiator", game =>
                {
                    Pick(game, game.Player1, picked);
                    var card = game.Player1.HandZone.Single();
                    Check(card.Id == picked && Has(card, "ONY_019e") && Generic.UsesChooseBoth(card), "the picked card is in hand, with both effects combined");
                });
                continue;
            }
            Pick(g, me, picked);
            var held = me.HandZone.Single();
            Check(held.Id == picked && Has(held, "ONY_019e") && Generic.UsesChooseBoth(held) && !others.Any(id => me.HandZone.Any(c => c.Id == id)),
                "only the picked card, with both effects combined");
            Check(!me.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id && t.ChooseOne > 0),
                "it is played without a choice");
        }
        // The enchantment combines a Choose One card: Power of the Wild gives +1/+1 and summons the Panther.
        var w = New(CardClass.DRUID); var p1 = w.Player1;
        var yeti = Summon(p1, Yeti);
        var wild = Core2026Proof.Add(p1, PowerOfTheWild); var plain = Core2026Proof.Add(p1, PowerOfTheWild);
        Generic.AddEnchantmentBlock(w, Cards.FromId("ONY_019e"), p1.Hero, wild);
        Check(Generic.UsesChooseBoth(wild) && !Generic.UsesChooseBoth(plain) && !p1.ChooseBoth, "on the card only, not the controller, not another copy");
        PlayHeld(w, p1, wild);
        Check(yeti.AttackDamage == 5 && yeti.Health == 6 && p1.BoardZone.Any(m => m.Card.Id == "EX1_160t"), "both effects");
    }

    private static void ShoulderCheck()
    {
        Stats("ONY_025", 1);
        Tradeable("ONY_025");
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        var fresh = (Minion)Play(g, me, Yeti); var foe = Summon(op, Wisp); var theirs = Summon(op, Yeti);
        var check = Core2026Proof.Add(me, "ONY_025");
        Check(CanTarget(me, check, fresh) && CanTarget(me, check, theirs) && !CanTarget(me, check, op.Hero) && !CanTarget(me, check, me.Hero), "a minion");
        Check(!CanAttack(me, fresh, foe), "(the fresh Yeti cannot attack)");
        Summon(me, AzureDrake);
        PlayHeld(g, me, check, fresh);
        Check(fresh.AttackDamage == 6 && fresh.Health == 6 && fresh.IsRush && Has(fresh, "ONY_025e"), "+2/+1 and Rush");
        Check(CanAttack(me, fresh, foe) && !CanAttack(me, fresh, op.Hero), "Rush: a minion on the turn it is played, not the hero");
        RoundTrip(g, "Shoulder Check", game =>
        {
            End(game); End(game);
            var f = At<Minion>(game, fresh);
            Check(f.AttackDamage == 6 && f.Health == 6 && CanAttack(game.Player1, f, game.Player2.Hero), "the buff lasts");
        });
        var enemy = New(CardClass.WARRIOR); var target = Summon(enemy.Player2, Yeti);
        Play(enemy, enemy.Player1, "ONY_025", target);
        Check(target.AttackDamage == 6 && target.Health == 6, "an enemy minion too");
    }

    private static void SpawnOfDeathwing()
    {
        Stats("ONY_035", 5, 6, 6);
        var killed = new HashSet<int>();
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = New(CardClass.WARLOCK, seed); var me = g.Player1; var op = g.Player2;
            var foes = new[] { Summon(op, Yeti), Summon(op, Golem) }; var mine = Summon(me, Yeti);
            var keep = new[] { Core2026Proof.Add(me, Fireball), Core2026Proof.Add(me, Wisp) };
            var theirHand = Core2026Proof.Add(op, Fireball);
            var spawn = (Minion)Play(g, me, "ONY_035");
            var dead = foes.Where(f => Dead(op, f)).ToArray();
            Check(dead.Length == 1 && !Dead(me, mine) && !Dead(me, spawn), "Battlecry: destroy one random enemy minion (not yours, not itself)");
            Check(me.HandZone.Count == 1 && keep.Count(k => me.HandZone.Contains(k)) == 1 && op.HandZone.Contains(theirHand) && me.GraveyardZone.Count(c => keep.Contains(c)) == 1,
                "discard one random card of your hand (not the opponent's)");
            killed.Add(Array.IndexOf(foes, dead[0]));
        }
        Check(killed.Count == 2, "at random");
        var empty = New(CardClass.WARLOCK);
        var lone = (Minion)Play(empty, empty.Player1, "ONY_035");
        Check(empty.Player1.BoardZone.Contains(lone) && empty.Player1.HandZone.Count == 0, "no enemy minion, no hand: nothing");
    }

    // ------------------------------------------------------------------------------------------------ Voyage to the Sunken City

    private static void Shellshot()
    {
        Stats("TID_075", 3);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem); var mine = Summon(me, Golem);
        Play(g, me, "TID_075");
        Check(golem.Damage == 6 && mine.Damage == 0 && op.Hero.Damage == 0 && me.Hero.Damage == 0, "3, then 2, then 1 damage to a random enemy minion (6 in all)");
        // Like CATA_491 (the same clause): the waves go on until one would deal 0, so Spell Damage adds waves (targets of 20 Health,
        // so none dies and every wave lands).
        foreach (var (drakes, total) in new[] { (1, 4 + 3 + 2 + 1), (2, 5 + 4 + 3 + 2 + 1) })
        {
            var boosted = New(CardClass.HUNTER); var targets = new[] { Summon(boosted.Player2, Golem), Summon(boosted.Player2, Golem) };
            foreach (var m in targets) m.BaseHealth = 20;
            for (int i = 0; i < drakes; i++) Summon(boosted.Player1, AzureDrake);
            Play(boosted, boosted.Player1, "TID_075");
            Check(Taken(targets) == total && boosted.Player2.Hero.Damage == 0 && boosted.Player1.BoardZone.All(m => m.Damage == 0),
                "Spell Damage +" + drakes + ": from " + (3 + drakes) + " down to 1 (" + total + " in all), enemy minions only");
        }
        var lone = New(CardClass.HUNTER); var yeti = Summon(lone.Player2, Yeti);
        Summon(lone.Player1, AzureDrake);
        Play(lone, lone.Player1, "TID_075");
        Check(Dead(lone.Player2, yeti) && lone.Player2.Hero.Damage == 0, "4 then 3 kill the Yeti; the last waves find no minion and hit nothing else");
        var split = new HashSet<string>();
        for (int seed = 1; seed <= 10; seed++)
        {
            var s = New(CardClass.HUNTER, seed); var a = Summon(s.Player2, Golem); var b = Summon(s.Player2, Golem);
            Play(s, s.Player1, "TID_075");
            Check(a.Damage + b.Damage == 6, "6 in all");
            split.Add(a.Damage + "/" + b.Damage);
        }
        Check(split.Count > 1, "each wave picks its target at random");
        var empty = New(CardClass.HUNTER);
        Play(empty, empty.Player1, "TID_075");
        Check(empty.Player2.Hero.Damage == 0, "no enemy minion: nothing");
    }

    private static void TidalRevenant()
    {
        Stats("TID_716", 8, 5, 8);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var revenant = Core2026Proof.Add(me, "TID_716");
        var mine = Summon(me, Golem);
        Check(CanTarget(me, revenant, op.Hero) && CanTarget(me, revenant, mine) && CanTarget(me, revenant, me.Hero), "any character");
        PlayHeld(g, me, revenant, op.Hero);
        Check(op.Hero.Damage == 5 && me.Hero.Armor == 8 && op.Hero.Armor == 0 && ((Minion)revenant).Card.IsRace(Race.ELEMENTAL),
            "Battlecry: 5 damage (no Spell Damage); you gain 8 Armor");
        Play(g, me, "TID_716", mine);
        Check(mine.Damage == 5 && me.Hero.Armor == 16, "a friendly minion can be the target; 8 more Armor");
    }

    private static void NavalMine()
    {
        Stats("TSC_001", 2, 0, 2);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var mine = (Minion)Play(g, me, "TSC_001");
        var foe = Summon(op, Yeti);
        Check(mine.Card.IsRace(Race.MECHANICAL) && op.Hero.Damage == 0, "a Mech; nothing on play");
        RoundTrip(g, "Naval Mine", game =>
        {
            Core2026Proof.Kill(game, At<Minion>(game, mine));
            Check(game.Player2.Hero.Damage == 4 && game.Player1.Hero.Damage == 0 && At<Minion>(game, foe).Damage == 0,
                "Deathrattle: 4 damage (no Spell Damage) to the enemy hero only");
        });
    }

    private static void Pufferfist()
    {
        Stats("TSC_002", 3, 3, 4);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var puffer = (Minion)Play(g, me, "TSC_002");
        var foes = new[] { Summon(op, Yeti), Summon(op, Golem) }; var mine = Summon(me, Yeti); var attacker = Summon(me, Wisp);
        Play(g, me, WarAxe);
        Core2026Proof.Attack(g, attacker, foes[1]);
        Check(op.Hero.Damage == 0 && foes[0].Damage == 0 && foes[1].Damage == 1, "a minion's attack: nothing");
        RoundTrip(g, "Pufferfist", game =>
        {
            var p = game.Player1; var o = game.Player2;
            HeroAttack(game, p, o.Hero);
            Check(o.Hero.Damage == 4 && At<Minion>(game, foes[0]).Damage == 1 && At<Minion>(game, foes[1]).Damage == 2,
                "after your hero attacks: 1 damage to every enemy");
            Check(At<Minion>(game, mine).Damage == 0 && At<Minion>(game, puffer).Damage == 0 && p.Hero.Damage == 0, "nothing on your side");
            End(game);
            Play(game, o, WarAxe);
            HeroAttack(game, o, p.Hero);
            Check(p.Hero.Damage == 3 && At<Minion>(game, puffer).Damage == 0 && At<Minion>(game, foes[0]).Damage == 1, "the enemy hero's attack: nothing");
        });
    }

    // A Dormant diver (Wave2Divers: 1 turn, on Pelican Diver's condition row TSC_647e): asleep for the opponent's turn (it cannot
    // attack; it cannot be attacked or targeted; TSC_647e on it), awake at the start of your next turn. The foe is an enemy minion
    // that can attack on the opponent's turn.
    private static Minion Dive(Game game, string id, Minion foe)
    {
        var me = game.Player1; var op = game.Player2;
        Check(Cards.FromId(id).Dormant?.Turns == 1 && Cards.FromId(id).Dormant.ConditionId == "TSC_647e", id + ": Dormant for 1 turn on TSC_647e");
        var diver = (Minion)Play(game, me, id);
        Check(diver.IsDormant && Has(diver, "TSC_647e") && !CanAttack(me, diver, foe) && !CanAttack(me, diver, op.Hero), "played Dormant");
        End(game);
        var fireball = Core2026Proof.Add(op, Fireball);
        Check(CanAttack(op, foe, me.Hero) && CanTarget(op, fireball, me.Hero), "(the opponent can attack and target)");
        Check(diver.IsDormant && !op.Options().Any(t => t.Target?.Id == diver.Id), "still Dormant on the opponent's turn: no attack or target on it");
        End(game);
        Check(!diver.IsDormant && !Has(diver, "TSC_647e") && CanAttack(me, diver, foe), "awake after 1 turn, and it can attack");
        return diver;
    }

    private static void PelicanDiver()
    {
        Stats("TSC_647", 1, 4, 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem);
        var diver = (Minion)Play(g, me, "TSC_647");
        Check(diver.IsDormant && diver.Card.IsRace(Race.BEAST) && diver.IsRush, "a Beast with Rush, Dormant");
        RoundTrip(g, "Pelican Diver (asleep)", game =>
        {
            End(game); End(game);
            var d = At<Minion>(game, diver);
            Check(!d.IsDormant && CanAttack(game.Player1, d, At<Minion>(game, foe)), "awake after 1 turn");
        });
        var h = New(CardClass.MAGE); var target = Summon(h.Player2, Golem);
        var awake = Dive(h, "TSC_647", target);
        AttackNow(h, h.Player1, awake, target);
        Check(target.Damage == 4 && Dead(h.Player1, awake), "it attacks for 4");
    }

    private static void GangplankDiver()
    {
        Stats("TSC_007", 5, 6, 4);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem);
        var diver = Dive(g, "TSC_007", foe);
        Check(diver.Card.IsRace(Race.PIRATE) && diver.IsRush, "a Pirate with Rush");
        RoundTrip(g, "Gangplank Diver", game =>
        {
            var p = game.Player1; var o = game.Player2; var d = At<Minion>(game, diver); var f = At<Minion>(game, foe);
            AttackNow(game, p, d, f);
            Check(f.Damage == 6 && d.Damage == 0, "Immune while attacking: the 7/7 deals it nothing");
            End(game);
            Core2026Proof.Attack(game, f, d);
            Check(d.Damage == 7 || Dead(p, d), "not Immune when attacked");
        });
    }

    private static void SlimescaleDiver()
    {
        Stats("TSC_013", 3, 2, 4);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var foe = Summon(op, Golem);
        var diver = Dive(g, "TSC_013", foe);
        Check(diver.Card.IsRace(Race.MURLOC) && diver.IsRush && diver.Poisonous, "a Murloc with Rush and Poisonous");
        RoundTrip(g, "Slimescale Diver", game =>
        {
            AttackNow(game, game.Player1, At<Minion>(game, diver), At<Minion>(game, foe));
            Check(Dead(game.Player2, At<Minion>(game, foe)), "Poisonous: the 7/7 dies");
        });
    }

    private static void SelfishShellfish()
    {
        Stats("TSC_935", 4, 7, 7);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var shellfish = (Minion)Play(g, me, "TSC_935");
        Check(shellfish.Card.IsRace(Race.BEAST) && op.HandZone.Count == 0, "a Beast; nothing on play");
        RoundTrip(g, "Selfish Shellfish", game =>
        {
            int deck = game.Player2.DeckZone.Count, mine = game.Player1.DeckZone.Count;
            Core2026Proof.Kill(game, At<Minion>(game, shellfish));
            Check(game.Player2.HandZone.Count == 2 && game.Player2.DeckZone.Count == deck - 2, "Deathrattle: your opponent draws 2 cards");
            Check(game.Player1.HandZone.Count == 0 && game.Player1.DeckZone.Count == mine, "you draw none");
        });
    }

    private static void DrawOnDeath(string id, int cost, int atk, int health, bool taunt)
    {
        Stats(id, cost, atk, health);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var minion = (Minion)Play(g, me, id);
        Check(minion.HasTaunt == taunt && minion.HasStealth == !taunt && me.HandZone.Count == 0, taunt ? "Taunt" : "Stealth");
        Check(minion.Card.IsRace(taunt ? Race.NAGA : Race.PIRATE), "its race from the row");
        RoundTrip(g, id, game =>
        {
            int deck = game.Player1.DeckZone.Count;
            Core2026Proof.Kill(game, At<Minion>(game, minion));
            Check(game.Player1.HandZone.Count == 1 && game.Player1.DeckZone.Count == deck - 1 && game.Player2.HandZone.Count == 0,
                "Deathrattle: you draw a card, the opponent none");
        });
    }

    private static void HolyMakiRoll()
    {
        Stats("TSC_952", 1);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var hurt = Summon(me, Golem); hurt.Damage = 5; me.Hero.Damage = 10; op.Hero.Damage = 10;
        var roll = Core2026Proof.Add(me, "TSC_952");
        Check(CanTarget(me, roll, hurt) && CanTarget(me, roll, op.Hero) && CanTarget(me, roll, me.Hero), "any character");
        PlayHeld(g, me, roll, hurt);
        Check(hurt.Damage == 3 && me.Hero.Damage == 10 && op.Hero.Damage == 10, "restore 2 Health to the target only");
        var again = me.HandZone.Single();
        Check(again.Card.Id == "TSC_952" && again[GameTag.GHOSTLY] == 1 && again.Cost == 1, "repeatable: a Ghostly copy in hand");
        RoundTrip(g, "Holy Maki Roll", game =>
        {
            var p = game.Player1;
            PlayHeld(game, p, At<IPlayable>(game, again), p.Hero);
            Check(p.Hero.Damage == 8 && p.HandZone.Count == 1 && p.HandZone[0][GameTag.GHOSTLY] == 1, "the copy restores 2 and gives another copy");
            End(game);
            Check(p.HandZone.Count == 0, "this turn only");
        });
    }

    private static void TwinFinFinTwin()
    {
        Stats("TSC_960", 3, 2, 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var left = Summon(me, Wisp); var right = Summon(me, Wisp);
        var foe = Summon(op, Yeti);
        var twin = (Minion)Play(g, me, "TSC_960");
        var twins = me.BoardZone.Where(m => m.Card.Id == "TSC_960").ToArray();
        Check(twins.Length == 2 && me.BoardZone.ToList().IndexOf(twins[1]) == me.BoardZone.ToList().IndexOf(twin) + 1, "Battlecry: a copy of it, on its right");
        Check(twins.All(t => t.IsRush && t.Card.IsRace(Race.MURLOC) && CanAttack(me, t, foe) && !CanAttack(me, t, op.Hero)), "both have Rush");
        Check(op.BoardZone.Count == 1 && me.BoardZone.Count == 4, "one copy only");
    }

    private static void Filletfighter()
    {
        Stats("TSC_963", 1, 3, 1);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var foe = Summon(op, Yeti);
        var fighter = Core2026Proof.Add(me, "TSC_963");
        Check(CanTarget(me, fighter, foe) && CanTarget(me, fighter, op.Hero) && CanTarget(me, fighter, me.Hero), "any character");
        PlayHeld(g, me, fighter, foe);
        Check(foe.Damage == 1 && ((Minion)fighter).Card.IsRace(Race.PIRATE), "Battlecry: 1 damage (no Spell Damage); a Pirate");
        Play(g, me, "TSC_963", op.Hero);
        Check(op.Hero.Damage == 1, "a hero too");
    }

    // ------------------------------------------------------------------------------------------------ Galakrond's Awakening

    private static void ArcaneAmplifier()
    {
        Stats("YOD_008", 3, 2, 5);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var amp = (Minion)Play(g, me, "YOD_008");
        Check(amp.Card.IsRace(Race.ELEMENTAL), "an Elemental");
        RoundTrip(g, "Arcane Amplifier", game =>
        {
            var p = game.Player1; var o = game.Player2;
            HeroPower(game, p, o.Hero);
            Check(o.Hero.Damage == 3, "your Hero Power deals 2 extra (1 + 2)");
            End(game);
            HeroPower(game, o, p.Hero);
            Check(p.Hero.Damage == 1, "not the opponent's");
            End(game);
            Core2026Proof.Kill(game, At<Minion>(game, amp));
            HeroPower(game, p, o.Hero);
            Check(o.Hero.Damage == 4, "gone with it");
        });
        var two = New(CardClass.MAGE);
        Play(two, two.Player1, "YOD_008"); Play(two, two.Player1, "YOD_008");
        HeroPower(two, two.Player1, two.Player2.Hero);
        Check(two.Player2.Hero.Damage == 5, "two of them: 2 extra each (1 + 4)");
    }

    private static void Waxmancy()
    {
        Stats("YOD_018", 2);
        for (int seed = 1; seed <= 5; seed++)
        {
            var g = New(CardClass.ROGUE, seed); var me = g.Player1;
            Play(g, me, "YOD_018");
            var offered = Offered(g, me);
            Check(offered.Length == 3 && offered.All(c => c.Type == CardType.MINION && c[GameTag.BATTLECRY] == 1
                && (c.Class == CardClass.ROGUE || c.Class == CardClass.NEUTRAL)) && offered.All(Pooled) && offered.Select(c => c.Id).Distinct().Count() == 3,
                "Discover: three Battlecry minions");
            int picked = me.Choice.Choices[2];
            var card = (IPlayable)g.IdEntityDic[picked];
            if (seed == 1)
            {
                RoundTrip(g, "Waxmancy", game =>
                {
                    Pick(game, game.Player1, picked);
                    var held = game.Player1.HandZone.Single();
                    Check(held.Id == picked && Has(held, "YOD_018e") && held.Cost == Math.Max(0, held.Card.Cost - 2), "the picked minion costs (2) less");
                });
                continue;
            }
            Pick(g, me, picked);
            Check(me.HandZone.Count == 1 && me.HandZone[0].Id == picked && Has(card, "YOD_018e") && card.Cost == Math.Max(0, card.Card.Cost - 2),
                "only the picked minion, at (2) less");
        }
    }

    private static void ExplosiveEvolution()
    {
        Stats("YOD_020", 2);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 6; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1; var op = g.Player2;
            var mine = Summon(me, Yeti); var foe = Summon(op, Wisp);
            var spell = Core2026Proof.Add(me, "YOD_020");
            Check(CanTarget(me, spell, mine) && CanTarget(me, spell, foe) && !CanTarget(me, spell, op.Hero), "a minion, on either side");
            PlayHeld(g, me, spell, mine);
            var now = me.BoardZone.Single();
            Check(now.Card.Cost == 7 && now.Card.Type == CardType.MINION && Pooled(now.Card) && now.Card.Id != Yeti, "a random minion that costs (3) more (4 to 7)");
            Play(g, me, "YOD_020", foe);
            var theirs = op.BoardZone.Single();
            Check(theirs.Card.Cost == 3 && Pooled(theirs.Card) && theirs.Controller == op, "an enemy minion too (0 to 3), staying theirs");
            seen.Add(now.Card.Id);
        }
        Check(seen.Count > 1, "random");
    }

    private static void Scalelord()
    {
        Stats("YOD_043", 5, 5, 6);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var murloc = Summon(me, MurlocRaider); var amalgam = Summon(me, Amalgam); var yeti = Summon(me, Yeti); var theirs = Summon(op, MurlocRaider);
        var lord = (Minion)Play(g, me, "YOD_043");
        Check(murloc.HasDivineShield && amalgam.HasDivineShield, "your Murlocs get Divine Shield (a minion of every type too)");
        Check(!yeti.HasDivineShield && !theirs.HasDivineShield && !lord.HasDivineShield && lord.Card.IsRace(Race.DRAGON), "not the others, not the enemy's; a Dragon");
    }
}
