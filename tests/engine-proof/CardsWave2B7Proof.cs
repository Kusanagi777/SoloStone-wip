using SabberStoneCore.Actions;
using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Wave2Play;

// Cards wave 2, batch B7 (CardSets/Standard/Wave2LichKingCardsGen.cs): March of the Lich King with its mini-set, Path of Arthas,
// and the hidden Core and Legacy copies of them and of older cards. Each card is played in a match and its effect checked: damage
// and its targets (with Spell Damage where the card is a spell and its row says so, and without it where it does not), random
// targets across seeds, Freeze, copies, stats and keywords, one-turn hero Attack, summons by id, Reborn, draws from the deck, discards,
// costs in hand (a next-card discount and an adaptive cost), Combo, Outcast, Discover and its pool, random generation, the
// Build-A-Beast craft, a history count, deathrattles given by an enchantment, triggers on the right side, and for a card with a
// trigger, an aura, a lasting enchantment or a pending choice a clone and snapshot round trip. A copy that is a reprint row
// (Reprints.ApplyAdded) plays its original's case under its own id (and CardsWave2Proof.Reprints plays it against the original);
// the case of an original from before the wave is played on the original too.
internal static class CardsWave2B7Proof
{
    private static readonly string[] Batch =
    {
        "CORE_ICC_466", "CORE_ICC_910", "CORE_LOOT_051", "CORE_LOOT_507", "CORE_RLK_042", "CS3_013", "CS3_017",
        "CS3_034", "LEG_CS3_013", "LEG_CS3_017", "LEG_CS3_034", "LEG_RLK_125", "LEG_RLK_705", "NX2_009", "NX2_012", "NX2_024",
        "NX2_050", "RLK_029", "RLK_042", "RLK_104", "RLK_119", "RLK_125", "RLK_207", "RLK_512", "RLK_532", "RLK_535", "RLK_539",
        "RLK_547", "RLK_550", "RLK_551", "RLK_573", "RLK_590", "RLK_705", "RLK_818", "RLK_821", "RLK_825", "RLK_910", "RLK_915",
        "RLK_916", "RLK_918", "RLK_921", "RLK_922", "RLK_926",
    };

    [GroupProof("cards-wave2-b7")]
    internal static void Run()
    {
        Check(Batch.All(AddedCards.Wave2.Contains), "B7 cards are wave-2 cards");
        // A card whose script is exactly another card's has that card's definition (Legacy: the same objects, its play requirements).
        _ = Cards.Count; // Cards first: it builds CardDefs.Instance, which must not start before it.
        var defs = SabberStoneCore.src.Loader.CardDefs.Instance.Get;
        foreach (var (id, other) in new[] { ("CORE_ICC_466", "BOT_224"), ("RLK_104", "UNG_848"), ("RLK_535", "EX1_310"),
            ("RLK_921", "LOOT_013") })
            Check(ReferenceEquals(defs[id].Power, defs[other].Power) && ReferenceEquals(Cards.FromId(id).Power, defs[other].Power)
                && Cards.FromId(id).PlayRequirements.OrderBy(p => p.Key).SequenceEqual((defs[other].PlayReqs ?? new Dictionary<PlayReq, int>()).OrderBy(p => p.Key)),
                id + " has the definition of " + other);
        Cases("cards wave 2 B7", Batch, new (string, Action)[]
        {
            ("CORE_ICC_466", SaroniteChainGang),
            ("CORE_ICC_910", () => { SpectralPillager("ICC_910"); Copy("CORE_ICC_910", "ICC_910", SpectralPillager); }),
            ("CORE_LOOT_051", () => { JasperSpellstone("LOOT_051"); Copy("CORE_LOOT_051", "LOOT_051", JasperSpellstone); }),
            ("CORE_LOOT_507", () => { DiamondSpellstone("LOOT_507"); Copy("CORE_LOOT_507", "LOOT_507", DiamondSpellstone); }),
            ("CORE_RLK_042", () => Copy("CORE_RLK_042", "RLK_042", HornOfWinter)), ("RLK_042", () => HornOfWinter("RLK_042")),
            ("CS3_013", () => ShadowedSpirit("CS3_013")), ("LEG_CS3_013", () => Copy("LEG_CS3_013", "CS3_013", ShadowedSpirit)),
            ("CS3_017", () => Glaivesmith("CS3_017")), ("LEG_CS3_017", () => Copy("LEG_CS3_017", "CS3_017", Glaivesmith)),
            ("CS3_034", () => Spellweaver("CS3_034")), ("LEG_CS3_034", () => Copy("LEG_CS3_034", "CS3_034", Spellweaver)),
            ("RLK_125", () => Obliterate("RLK_125")), ("LEG_RLK_125", () => Copy("LEG_RLK_125", "RLK_125", Obliterate)),
            ("RLK_705", () => GraveyardShift("RLK_705")), ("LEG_RLK_705", () => Copy("LEG_RLK_705", "RLK_705", GraveyardShift)),
            ("NX2_009", ColdStorage), ("NX2_012", Rake), ("NX2_024", ShamblingChow), ("NX2_050", Mistake), ("RLK_029", ShatterskinGargoyle),
            ("RLK_104", StreetSweeper), ("RLK_119", DrakkariEmbalmer), ("RLK_207", FierceOutsider), ("RLK_512", GlacialAdvance),
            ("RLK_532", WalkingDead), ("RLK_535", SavageYmirjar), ("RLK_539", DarKhanDrathir), ("RLK_547", PrismaticElemental),
            ("RLK_550", Rotgill), ("RLK_551", BlightbloodBerserker), ("RLK_573", GhostlyStrike), ("RLK_590", TheSunwell),
            ("RLK_818", RicochetShot), ("RLK_821", ScourgeTamer), ("RLK_825", Shockspitter), ("RLK_910", ShadowSuffusion),
            ("RLK_915", AmberWhelp), ("RLK_916", DaringDrake), ("RLK_918", ForQuelThalas), ("RLK_921", SanguineSoldier),
            ("RLK_922", SealOfBlood), ("RLK_926", BloodiedKnight),
        });
    }

    private const string Yeti = "CS2_182"; // 4/5, no keyword, cost 4
    private const string Golem = "CS2_186"; // 7/7, cost 7
    private const string Wisp = "CS2_231"; // 1/1, cost 0
    private const string Crocolisk = "CS2_120"; // 2/3 Beast, cost 2
    private const string MurlocRaider = "CS2_168"; // 2/1 Murloc
    private const string Amalgam = "GIL_681"; // 1/2 of every type
    private const string AzureDrake = "EX1_284"; // 4/5 (37.0 rebalance; was 4/4) Dragon, Spell Damage +1, cost 5
    private const string WarAxe = "CS2_106"; // 3/2 weapon
    private const string Fireball = "CS2_029"; // a Mage spell, cost 4
    private const string ArcaneIntellect = "CS2_023"; // a Mage spell, cost 3
    private const string Innervate = "EX1_169"; // a spell with no target, cost 0
    private const string Claw = "CS2_005"; // 2 Armor, cost 1
    private const string Felblade = "BT_814"; // an Outcast minion, cost 4
    private const string Zombie = "RLK_705t"; // 1/1 Undead with Reborn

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

    private static void HeroAttack(Game game, Controller player, ICharacter target)
    {
        var attack = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target?.Id);
        Check(attack != null && game.Process(attack), "hero attack accepted");
    }

    private static void Pick(Game game, Controller player, int choice) => Check(game.Process(ChooseTask.Pick(player, choice)), "pick accepted");

    private static Card[] Offered(Game game, Controller player) =>
        player.Choice?.Choices.Select(id => game.IdEntityDic[id].Card).ToArray() ?? Array.Empty<Card>();

    private static int Taken(IEnumerable<ICharacter> characters) => characters.Sum(c => c.Damage);

    // Plays the held card with this much mana already spent this turn (of 10).
    private static void PlaySpent(Game game, Controller player, IPlayable source, int used, ICharacter target = null)
    {
        player.BaseMana = 10; player.UsedMana = used; player.TemporaryMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target?.Id);
        Check(task != null && game.Process(task), "legal play accepted: " + source.Card.Id);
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
            && card.Class == original.Class && card[GameTag.COST_BLOOD] == original[GameTag.COST_BLOOD]
            && card[GameTag.COST_FROST] == original[GameTag.COST_FROST] && card[GameTag.COST_UNHOLY] == original[GameTag.COST_UNHOLY]
            && card.PlayRequirements.OrderBy(p => p.Key).SequenceEqual(original.PlayRequirements.OrderBy(p => p.Key)),
            id + " reprints " + originalId + " (same card, same numbers, same targeting)");
        play(id);
    }

    // A random card a task made: never a wave card (they are in no pool).
    private static bool Pooled(Card card) => card != null && !AddedCards.Contains(card.Id) && !AddedCards.Wave2Support.Contains(card.Id);

    // ------------------------------------------------------------------------------------------------ copies of older cards

    private static void SaroniteChainGang()
    {
        Stats("CORE_ICC_466", 4, 2, 3);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        var left = Summon(me, Wisp);
        var gang = (Minion)Play(g, me, "CORE_ICC_466");
        var board = me.BoardZone.ToList();
        int at = board.IndexOf(gang);
        Check(board.Count == 3 && board[at + 1].Card.Id == "CORE_ICC_466" && board.Contains(left), "Battlecry: a copy of it on its right");
        Check(gang.HasTaunt && board[at + 1].HasTaunt && board[at + 1].AttackDamage == 2 && board[at + 1].Health == 3 && op.BoardZone.Count == 0,
            "both 2/3 Taunt; one copy (the copy has no Battlecry of its own to run); nothing for the opponent");
    }

    private static void SpectralPillager(string id)
    {
        Stats(id, 6, 5, 5);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var first = Core2026Proof.Add(me, id);
        Check(!CanTarget(me, first, golem) && CanPlay(me, first), "no Combo: no target");
        PlayHeld(g, me, first);
        Check(golem.Damage == 0 && op.Hero.Damage == 0, "no Combo: nothing");
        var g2 = New(CardClass.ROGUE); var me2 = g2.Player1; var op2 = g2.Player2;
        var golem2 = Summon(op2, Golem);
        Play(g2, me2, Wisp); Play(g2, me2, Wisp);
        var combo = Core2026Proof.Add(me2, id);
        Check(CanTarget(me2, combo, golem2) && CanTarget(me2, combo, op2.Hero), "Combo: any character");
        PlayHeld(g2, me2, combo, golem2);
        Check(golem2.Damage == 2, "Combo: damage equal to the other cards played this turn (2)");
        var g3 = New(CardClass.ROGUE); var me3 = g3.Player1; var op3 = g3.Player2;
        Play(g3, me3, Wisp); Play(g3, me3, Wisp); Play(g3, me3, Wisp);
        Play(g3, me3, id, op3.Hero);
        Check(op3.Hero.Damage == 3, "three other cards: 3");
    }

    private static void JasperSpellstone(string id)
    {
        Stats(id, 1);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti);
        var stone = Core2026Proof.Add(me, id);
        Check(CanTarget(me, stone, yeti) && !CanTarget(me, stone, op.Hero), "a minion only");
        PlayHeld(g, me, stone, yeti);
        Check(yeti.Damage == 2, "2 damage");
        var up = New(CardClass.DRUID); var p = up.Player1;
        var held = Core2026Proof.Add(p, id);
        Play(up, p, Claw);
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id == id && p.Hero.Armor == 2, "2 Armor: not yet");
        RoundTrip(up, "Jasper Spellstone", game =>
        {
            Play(game, game.Player1, Claw);
            Check(game.Player1.HandZone.Count == 1 && game.Player1.HandZone[0].Card.Id == "LOOT_051t1", "3 Armor gained: it upgrades (LOOT_051t1)");
        });
        var opp = New(CardClass.DRUID); var mine = Core2026Proof.Add(opp.Player1, id);
        End(opp); Play(opp, opp.Player2, Claw); Play(opp, opp.Player2, Claw);
        Check(opp.Player1.HandZone.Single().Card.Id == id, "the opponent's Armor does not upgrade it");
    }

    private static void DiamondSpellstone(string id)
    {
        Stats(id, 7);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        foreach (var dead in new[] { Summon(me, Yeti), Summon(me, Crocolisk), Summon(me, Crocolisk), Summon(op, Golem) }) Core2026Proof.Kill(g, dead);
        for (int seed = 1; seed <= 4; seed++)
        {
            var s = New(CardClass.PRIEST, seed); var p = s.Player1;
            foreach (var dead in new[] { Summon(p, Yeti), Summon(p, Crocolisk), Summon(p, Crocolisk), Summon(s.Player2, Golem) }) Core2026Proof.Kill(s, dead);
            Play(s, p, id);
            var back = p.BoardZone.Select(m => m.Card.Id).OrderBy(x => x).ToArray();
            Check(back.SequenceEqual(new[] { Crocolisk, Yeti }) && s.Player2.BoardZone.Count == 0, "2 different friendly minions (a Yeti and a Crocolisk), not the enemy's");
        }
        var up = New(CardClass.PRIEST); var held = Core2026Proof.Add(up.Player1, id);
        for (int i = 0; i < 3; i++) Play(up, up.Player1, Innervate);
        Check(up.Player1.HandZone.Single().Card.Id == id, "3 spells: not yet");
        RoundTrip(up, "Diamond Spellstone", game =>
        {
            Play(game, game.Player1, Innervate);
            Check(game.Player1.HandZone.Single().Card.Id == "LOOT_507t", "4 spells cast: it upgrades (LOOT_507t)");
        });
        var opp = New(CardClass.PRIEST); Core2026Proof.Add(opp.Player1, id);
        End(opp); for (int i = 0; i < 4; i++) Play(opp, opp.Player2, Innervate);
        Check(opp.Player1.HandZone.Single().Card.Id == id, "the opponent's spells do not upgrade it");
    }

    // ------------------------------------------------------------------------------------------------ Path of Arthas, Core, Legacy

    private static void HornOfWinter(string id)
    {
        Stats(id, 0);
        Check(Cards.FromId(id)[GameTag.COST_FROST] == 2 && Cards.FromId(id).Class == CardClass.DEATHKNIGHT, "a Death Knight card with two Frost runes");
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1;
        PlaySpent(g, me, Core2026Proof.Add(me, id), 5);
        Check(me.UsedMana == 3 && me.RemainingMana == 7, "refresh 2 Mana Crystals (5 spent: 3)");
        PlaySpent(g, me, Core2026Proof.Add(me, id), 1);
        Check(me.UsedMana == 0, "never below 0 (1 spent: 0)");
    }

    private static void ShadowedSpirit(string id)
    {
        Stats(id, 3, 4, 3);
        var g = New(CardClass.PRIEST); var me = g.Player1; var op = g.Player2;
        var spirit = (Minion)Play(g, me, id); var theirs = Summon(op, Yeti);
        Check(spirit.HasDeathrattle && spirit.Card.IsRace(Race.UNDEAD), "an Undead with a Deathrattle");
        Core2026Proof.Kill(g, spirit);
        Check(op.Hero.Damage == 3 && me.Hero.Damage == 0 && theirs.Damage == 0, "Deathrattle: 3 damage to the enemy hero only");
    }

    private static void Glaivesmith(string id)
    {
        Stats(id, 3, 3, 3);
        Check(Cards.FromId(id)[GameTag.BATTLECRY] == 0 && Cards.FromId(id).IsRace(Race.DEMON), "a Demon; Outcast, no Battlecry");
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, Wisp);
        var edge = Core2026Proof.Add(me, id);
        PlayHeld(g, me, edge);
        Check(me.Hero.AttackDamage == 3 && op.Hero.AttackDamage == 0, "Outcast: your hero +3 Attack");
        RoundTrip(g, "Gan'arg Glaivesmith", game =>
        {
            End(game);
            Check(game.Player1.Hero[GameTag.ATK] == 0, "this turn only");
        });
        var mid = New(CardClass.DEMONHUNTER); var p = mid.Player1;
        Core2026Proof.Add(p, Wisp); var middle = Core2026Proof.Add(p, id); Core2026Proof.Add(p, Wisp);
        PlayHeld(mid, p, middle);
        Check(p.Hero.AttackDamage == 0, "from the middle: nothing");
    }

    private static void Spellweaver(string id)
    {
        Stats(id, 9, 4, 12);
        var spells = new[] { Fireball, ArcaneIntellect, Innervate, Claw };
        var g = WithDeck(CardClass.MAGE, Yeti, Enumerable.Range(0, 12).Select(i => spells[i % 4]).ToArray());
        var me = g.Player1;
        int deck = me.DeckZone.Count;
        Core2026Proof.Add(me, Wisp);
        Play(g, me, id);
        Check(me.HandZone.Count == 10 && me.HandZone.Skip(1).All(c => c.Card.Type == CardType.SPELL) && me.DeckZone.Count == deck - 9
            && me.DeckZone.Count(c => c.Card.Type == CardType.SPELL) == 3, "Battlecry: draw spells until your hand is full (9 spells, no minion)");
        var few = WithDeck(CardClass.MAGE, Yeti, Fireball, ArcaneIntellect, Innervate);
        var p = few.Player1;
        Play(few, p, id);
        Check(p.HandZone.Count == 3 && p.HandZone.Select(c => c.Card.Id).OrderBy(x => x).SequenceEqual(new[] { Fireball, ArcaneIntellect, Innervate }.OrderBy(x => x))
            && p.DeckZone.All(c => c.Card.Id == Yeti) && few.Player2.HandZone.Count == 0, "only spells, until none is left; the opponent draws nothing");
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 6; seed++)
        {
            var r = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true, History = true, Logging = false,
                FormatType = FormatType.FT_WILD, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
                Player1Deck = Enumerable.Repeat(Cards.FromId(Yeti), 15).Concat(spells.Select(Cards.FromId)).Concat(Enumerable.Repeat(Cards.FromId(Yeti), 11)).ToList(),
                Player2Deck = Enumerable.Repeat(Cards.FromId(Yeti), 30).ToList() });
            r.StartGame();
            foreach (var c in r.Player1.HandZone.ToArray()) { r.Player1.HandZone.Remove(c); r.Player1.SetasideZone.Add(c); }
            for (int i = 0; i < 9; i++) Core2026Proof.Add(r.Player1, Wisp);
            Play(r, r.Player1, id);
            seen.Add(r.Player1.HandZone.Last().Card.Id);
        }
        Check(seen.Count > 1, "a random spell of the deck");
    }

    private static void Obliterate(string id)
    {
        Stats(id, 2);
        Check(Cards.FromId(id)[GameTag.COST_BLOOD] == 1, "one Blood rune");
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        Summon(me, AzureDrake);
        var mine = Summon(me, Yeti); var golem = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, id);
        Check(CanTarget(me, spell, mine) && CanTarget(me, spell, golem) && !CanTarget(me, spell, op.Hero), "any minion");
        PlayHeld(g, me, spell, golem);
        Check(Dead(op, golem) && me.Hero.Damage == 3 && op.Hero.Damage == 0, "destroy it; 3 damage to your hero (no Spell Damage)");
        Play(g, me, id, mine);
        Check(Dead(me, mine) && me.Hero.Damage == 6, "your own minion too");
    }

    private static void GraveyardShift(string id)
    {
        Stats(id, 3);
        Stats(Zombie, 1, 1, 1);
        Check(Cards.FromId(id)[GameTag.COST_UNHOLY] == 1, "one Unholy rune");
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1;
        Play(g, me, id);
        Check(me.BoardZone.Count == 2 && me.BoardZone.All(m => m.Card.Id == Zombie && m.Card.IsRace(Race.UNDEAD) && m[GameTag.REBORN] == 1)
            && g.Player2.BoardZone.Count == 0, "two 1/1 Undead Zombies with Reborn");
        var zombie = me.BoardZone[0];
        Core2026Proof.Kill(g, zombie);
        Check(me.BoardZone.Count == 2 && me.BoardZone.All(m => m.Card.Id == Zombie) && me.BoardZone.Count(m => m[GameTag.REBORN] == 0) == 1,
            "Reborn: it comes back once");
        var six = New(CardClass.DEATHKNIGHT); for (int i = 0; i < 6; i++) Summon(six.Player1, Wisp);
        Play(six, six.Player1, id);
        Check(six.Player1.BoardZone.Count == 7 && six.Player1.BoardZone.Count(m => m.Card.Id == Zombie) == 1, "one free slot: one Zombie");
        var full = New(CardClass.DEATHKNIGHT); for (int i = 0; i < 7; i++) Summon(full.Player1, Wisp);
        Check(!CanPlay(full.Player1, Core2026Proof.Add(full.Player1, id)), "a full board: not playable");
    }

    // ------------------------------------------------------------------------------------------------ March of the Lich King

    private static void ColdStorage()
    {
        Stats("NX2_009", 1);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var theirs = Summon(op, Yeti); var mine = Summon(me, Crocolisk);
        var spell = Core2026Proof.Add(me, "NX2_009");
        Check(CanTarget(me, spell, theirs) && CanTarget(me, spell, mine) && !CanTarget(me, spell, op.Hero), "a minion, either side");
        PlayHeld(g, me, spell, theirs);
        Check(theirs.IsFrozen && me.HandZone.Count == 1 && me.HandZone[0].Card.Id == Yeti && me.HandZone[0].Controller == me && op.HandZone.Count == 0
            && !mine.IsFrozen, "Freeze it; a copy of it in your hand");
        Play(g, me, "NX2_009", mine);
        Check(mine.IsFrozen && me.HandZone.Count == 2 && me.HandZone[1].Card.Id == Crocolisk, "your own minion too");
    }

    private static void Rake()
    {
        Stats("NX2_012", 2);
        var g = New(CardClass.DRUID); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var spell = Core2026Proof.Add(me, "NX2_012");
        Check(CanTarget(me, spell, golem) && !CanTarget(me, spell, op.Hero), "a minion only");
        PlayHeld(g, me, spell, golem);
        Check(me.Hero.AttackDamage == 2 && golem.Damage == 2, "your hero +2 Attack; damage equal to its Attack (2)");
        RoundTrip(g, "Rake", game =>
        {
            End(game);
            Check(game.Player1.Hero[GameTag.ATK] == 0, "this turn only");
        });
        var w = New(CardClass.DRUID); var p = w.Player1; var golem2 = Summon(w.Player2, Golem);
        Play(w, p, WarAxe);
        Play(w, p, "NX2_012", golem2);
        Check(p.Hero.AttackDamage == 5 && golem2.Damage == 5, "the hero's Attack with a 3-Attack weapon: 5");
        var sd = New(CardClass.DRUID); var q = sd.Player1; var golem3 = Summon(sd.Player2, Golem);
        Summon(q, AzureDrake);
        Play(sd, q, "NX2_012", golem3);
        Check(golem3.Damage == 3, "Spell Damage +1: 3");
    }

    private static void ShamblingChow()
    {
        Stats("NX2_024", 1, 2, 3);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1; var op = g.Player2;
        var chow = (Minion)Play(g, me, "NX2_024");
        Check(chow.IsRush && chow.Card.IsRace(Race.UNDEAD) && chow.HasDeathrattle, "Rush; an Undead");
        Core2026Proof.Kill(g, chow);
        Check(me.Hero.Damage == 4 && op.Hero.Damage == 0, "Deathrattle: 4 damage to your hero");
    }

    private static void Mistake()
    {
        Stats("NX2_050", 1, 1, 3);
        var g = New(CardClass.MAGE); var me = g.Player1;
        var mistake = (Minion)Play(g, me, "NX2_050");
        Check(new[] { Race.BEAST, Race.MURLOC, Race.DRAGON, Race.UNDEAD, Race.DEMON, Race.MECHANICAL, Race.PIRATE, Race.ELEMENTAL, Race.TOTEM, Race.NAGA }
            .All(mistake.Card.IsRace) && !mistake.HasDeathrattle && !mistake.HasTaunt && me.HandZone.Count == 0 && g.Player2.Hero.Damage == 0,
            "every minion type; nothing else");
        int deck = me.DeckZone.Count;
        Core2026Proof.Kill(g, mistake);
        Check(me.HandZone.Count == 0 && me.DeckZone.Count == deck && me.BoardZone.Count == 0 && g.Player2.Hero.Damage == 0, "no Deathrattle either");
    }

    private static void ShatterskinGargoyle()
    {
        Stats("RLK_029", 6, 4, 6);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1; var op = g.Player2;
            var gargoyle = (Minion)Play(g, me, "RLK_029"); var mine = Summon(me, Golem); var theirs = Summon(op, Golem);
            Check(gargoyle.HasTaunt && gargoyle.Card.IsRace(Race.UNDEAD), "Taunt; an Undead");
            Core2026Proof.Kill(g, gargoyle);
            Check(Taken(new ICharacter[] { op.Hero, theirs }) == 4 && mine.Damage == 0 && me.Hero.Damage == 0, "Deathrattle: 4 damage to a random enemy");
            hero |= op.Hero.Damage == 4; minion |= theirs.Damage == 4;
        }
        Check(hero && minion, "the enemy hero or a minion, random");
    }

    private static void StreetSweeper()
    {
        Stats("RLK_104", 4, 2, 2);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var mine = Summon(me, Yeti); var theirs = Summon(op, Golem);
        var sweeper = (Minion)Play(g, me, "RLK_104");
        Check(mine.Damage == 2 && theirs.Damage == 2 && sweeper.Damage == 0 && me.Hero.Damage == 0 && op.Hero.Damage == 0,
            "Battlecry: 2 damage to all other minions, both sides; not itself, not the heroes");
    }

    private static void DrakkariEmbalmer()
    {
        Stats("RLK_119", 3, 3, 4);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var undead = Summon(me, "CS3_013"); var yeti = Summon(me, Yeti); var amalgam = Summon(me, Amalgam); var theirs = Summon(op, "CS3_013");
        var embalmer = Core2026Proof.Add(me, "RLK_119");
        Check(CanTarget(me, embalmer, undead) && CanTarget(me, embalmer, amalgam) && !CanTarget(me, embalmer, yeti) && !CanTarget(me, embalmer, theirs)
            && !CanTarget(me, embalmer, me.Hero), "a friendly Undead (a minion of every type too); not another minion, not an enemy's");
        PlayHeld(g, me, embalmer, undead);
        Check(undead[GameTag.REBORN] == 1 && amalgam[GameTag.REBORN] == 0, "Battlecry: it gets Reborn");
        RoundTrip(g, "Drakkari Embalmer", game =>
        {
            var p = game.Player1;
            Core2026Proof.Kill(game, At<Minion>(game, undead));
            var back = p.BoardZone.Where(m => m.Card.Id == "CS3_013").ToArray();
            Check(back.Length == 1 && back[0].Health == 1 && back[0][GameTag.REBORN] == 0 && game.Player2.Hero.Damage == 3, "it dies and comes back with 1 Health");
        });
        var none = New(); Play(none, none.Player1, "RLK_119");
        Check(none.Player1.BoardZone.Count == 1, "no Undead: played without a target");
    }

    private static void FierceOutsider()
    {
        Stats("RLK_207", 1, 2, 1);
        var g = New(CardClass.DEMONHUNTER); var me = g.Player1;
        var blade = Core2026Proof.Add(me, Felblade); var yeti = Core2026Proof.Add(me, Yeti);
        var outsider = Core2026Proof.Add(me, "RLK_207");
        PlayHeld(g, me, outsider);
        Check(((Minion)outsider).IsRush && blade.Cost == 3 && yeti.Cost == 4, "Outcast: your next Outcast card costs (1) less; not another card");
        var later = Core2026Proof.Add(me, Felblade);
        g.AuraUpdate();
        Check(later.Cost == 3, "an Outcast card drawn later too");
        RoundTrip(g, "Fierce Outsider", game =>
        {
            var p = game.Player1;
            PlayHeld(game, p, At<IPlayable>(game, blade));
            Check(At<IPlayable>(game, later).Cost == 4, "only the next one");
        });
        var keep = New(CardClass.DEMONHUNTER); var k = keep.Player1;
        var b2 = Core2026Proof.Add(k, Felblade); Core2026Proof.Add(k, Yeti); var o2 = Core2026Proof.Add(k, "RLK_207");
        PlayHeld(keep, k, o2);
        Play(keep, k, Wisp); End(keep); End(keep);
        Check(b2.Cost == 3, "a card that is not Outcast, and the turn ending, keep it");
        var mid = New(CardClass.DEMONHUNTER); var m = mid.Player1;
        var b3 = Core2026Proof.Add(m, Felblade); var o3 = Core2026Proof.Add(m, "RLK_207"); Core2026Proof.Add(m, Wisp);
        PlayHeld(mid, m, o3);
        Check(b3.Cost == 4, "from the middle: nothing");
    }

    private static void GlacialAdvance()
    {
        Stats("RLK_512", 3);
        Check(Cards.FromId("RLK_512")[GameTag.COST_FROST] == 1, "one Frost rune");
        var g = New(CardClass.DEATHKNIGHT); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var fire = Core2026Proof.Add(me, Fireball); var yeti = Core2026Proof.Add(me, Yeti);
        var spell = Core2026Proof.Add(me, "RLK_512");
        Check(CanTarget(me, spell, golem) && CanTarget(me, spell, op.Hero) && CanTarget(me, spell, me.Hero), "any character");
        PlayHeld(g, me, spell, golem);
        Check(golem.Damage == 4 && fire.Cost == 2 && yeti.Cost == 4, "4 damage; your next spell costs (2) less, not a minion");
        RoundTrip(g, "Glacial Advance", game =>
        {
            var p = game.Player1;
            var second = Core2026Proof.Add(p, Fireball);
            game.AuraUpdate();
            Check(second.Cost == 2, "any spell in hand");
            PlayHeld(game, p, At<IPlayable>(game, fire), game.Player2.Hero);
            Check(second.Cost == 4, "the next spell only");
        });
        var end = New(CardClass.DEATHKNIGHT); var q = end.Player1;
        var f2 = Core2026Proof.Add(q, Fireball);
        Play(end, q, "RLK_512", end.Player2.Hero);
        Check(f2.Cost == 2, "this turn:");
        End(end); End(end);
        Check(f2.Cost == 4, "gone at the end of the turn");
        var sd = New(CardClass.DEATHKNIGHT); Summon(sd.Player1, AzureDrake);
        Play(sd, sd.Player1, "RLK_512", sd.Player2.Hero);
        Check(sd.Player2.Hero.Damage == 5, "Spell Damage +1: 5");
    }

    private static void WalkingDead()
    {
        Stats("RLK_532", 3, 2, 5);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        Core2026Proof.Add(me, "RLK_532"); Core2026Proof.Add(me, Wisp);
        RoundTrip(g, "Walking Dead", game =>
        {
            var p = game.Player1;
            Play(game, p, "RLK_535");
            var dead = p.BoardZone.Where(m => m.Card.Id == "RLK_532").ToArray();
            Check(p.HandZone.Count == 0 && dead.Length == 1 && dead[0].HasTaunt && dead[0].AttackDamage == 2 && dead[0].Health == 5
                && game.Player2.BoardZone.Count == 0, "discarded: it is summoned (2/5 Taunt)");
        });
        bool kept = false, discarded = false;
        for (int seed = 1; seed <= 8; seed++)
        {
            var r = New(CardClass.WARLOCK, seed); var p = r.Player1;
            var walking = Core2026Proof.Add(p, "RLK_532"); Core2026Proof.Add(p, Wisp); Core2026Proof.Add(p, Wisp);
            Play(r, p, "RLK_535");
            bool gone = !p.HandZone.Contains(walking);
            Check(p.BoardZone.Count(m => m.Card.Id == "RLK_532") == (gone ? 1 : 0) && p.HandZone.Count == 1, "summoned only when it is the card discarded");
            kept |= !gone; discarded |= gone;
        }
        Check(kept && discarded, "(both cases seen)");
        var played = New(CardClass.WARLOCK); Play(played, played.Player1, "RLK_532");
        Check(played.Player1.BoardZone.Count == 1, "played: one, nothing more");
        var theirs = New(CardClass.WARLOCK); Core2026Proof.Add(theirs.Player2, "RLK_532");
        Play(theirs, theirs.Player1, "RLK_535");
        Check(theirs.Player2.HandZone.Count == 1 && theirs.Player2.BoardZone.Count == 0, "(the opponent's in hand is not discarded)");
    }

    private static void SavageYmirjar()
    {
        Stats("RLK_535", 5, 7, 7);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        foreach (var id in new[] { Wisp, Yeti, Fireball }) Core2026Proof.Add(me, id);
        Core2026Proof.Add(op, Yeti);
        var ymirjar = (Minion)Play(g, me, "RLK_535");
        Check(ymirjar.IsRush && ymirjar.Card.IsRace(Race.UNDEAD) && me.HandZone.Count == 1 && op.HandZone.Count == 1, "Rush; Battlecry: discard 2 of your cards");
    }

    private static void DarKhanDrathir()
    {
        Stats("RLK_539", 7, 6, 6);
        var g = New(CardClass.WARLOCK); var me = g.Player1; var op = g.Player2;
        me.Hero.Damage = 10;
        var darkhan = (Minion)Play(g, me, "RLK_539");
        var theirs = Summon(op, Golem); var mine = Summon(me, Golem);
        Check(darkhan.HasLifeSteal, "Lifesteal");
        RoundTrip(g, "Dar'Khan Drathir", game =>
        {
            End(game);
            Check(game.Player2.Hero.Damage == 6 && game.Player1.Hero.Damage == 4 && At<Minion>(game, theirs).Damage == 0 && At<Minion>(game, mine).Damage == 0,
                "your turn ends: 6 damage to the enemy hero only, healing you 6");
            End(game);
            Check(game.Player2.Hero.Damage == 6 && game.Player1.Hero.Damage == 4, "not when their turn ends");
        });
    }

    private static void PrismaticElemental()
    {
        Stats("RLK_547", 2, 1, 3);
        var classes = new HashSet<CardClass>();
        for (int seed = 1; seed <= 6; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1;
            Play(g, me, "RLK_547");
            var offered = Offered(g, me);
            Check(offered.Length == 3 && offered.All(c => c.Type == CardType.SPELL && c.Class != CardClass.NEUTRAL && c.Collectible && Pooled(c))
                && offered.Select(c => c.Id).Distinct().Count() == 3, "Discover: three class spells");
            foreach (var c in offered) classes.Add(c.Class);
            int picked = me.Choice.Choices[1];
            if (seed == 1)
            {
                RoundTrip(g, "Prismatic Elemental", game =>
                {
                    PlayerDecisionProof.Answer(game, picked);
                    var held = game.Player1.HandZone.Single();
                    Check(held.Id == picked && Has(held, "RLK_547e") && held.Cost == Math.Max(0, held.Card.Cost - 1), "the picked spell costs (1) less");
                });
                continue;
            }
            PlayerDecisionProof.Answer(g, picked);
            var card = me.HandZone.Single();
            // A Shatter pick (upstream 0.7.0) splits and recombines in hand, and the engine's recombine adds both halves' discounts.
            bool discounted = card.Card.Shatter != null ? card.Cost < card.Card.Cost : card.Cost == Math.Max(0, card.Card.Cost - 1);
            Check(card.Card.Shatter == null ? card.Id == picked : card.Card.Id == card.Card.Shatter.ParentId, "the picked spell is held: " + card.Card.Id);
            Check(Has(card, "RLK_547e") && discounted && g.Player2.HandZone.Count == 0,
                "only the picked spell, at (1) less: " + card.Card.Id + " " + card.Cost + "/" + card.Card.Cost + " opp hand " + g.Player2.HandZone.Count + " ench " + Has(card, "RLK_547e"));
        }
        Check(classes.Count > 2 && classes.Any(c => c != CardClass.SHAMAN), "a spell from any class");
    }

    private static void Rotgill()
    {
        Stats("RLK_550", 5, 3, 6);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var croc = Summon(me, Crocolisk); var theirs = Summon(op, Yeti);
        var rotgill = (Minion)Play(g, me, "RLK_550");
        Check(Has(yeti, "RLK_550e") && Has(croc, "RLK_550e") && !Has(rotgill, "RLK_550e") && !Has(theirs, "RLK_550e")
            && yeti.HasDeathrattle && !theirs.HasDeathrattle, "Battlecry: your other minions get the Deathrattle; not it, not the enemy's");
        Check(rotgill.Card.IsRace(Race.UNDEAD) && rotgill.Card.IsRace(Race.MURLOC), "an Undead and a Murloc");
        RoundTrip(g, "Rotgill", game =>
        {
            var p = game.Player1;
            Core2026Proof.Kill(game, At<Minion>(game, croc));
            var y = At<Minion>(game, yeti); var r = At<Minion>(game, rotgill); var t = At<Minion>(game, theirs);
            Check(y.AttackDamage == 5 && y.Health == 6 && r.AttackDamage == 4 && r.Health == 7 && t.AttackDamage == 4 && t.Health == 5
                && Has(y, "RLK_550e2"), "Deathrattle: your minions +1/+1, not the enemy's");
            Core2026Proof.Kill(game, y);
            Check(r.AttackDamage == 5 && r.Health == 8, "the other one too");
        });
    }

    private static void BlightbloodBerserker()
    {
        Stats("RLK_551", 7, 3, 8);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1; var op = g.Player2;
            var berserker = (Minion)Play(g, me, "RLK_551"); var mine = Summon(me, Golem); var theirs = Summon(op, Golem);
            Check(berserker.HasTaunt && berserker.HasLifeSteal && berserker[GameTag.REBORN] == 1 && berserker.Card.IsRace(Race.UNDEAD),
                "Taunt, Lifesteal, Reborn; an Undead");
            Core2026Proof.Kill(g, berserker);
            Check(Taken(new ICharacter[] { op.Hero, theirs }) == 3 && mine.Damage == 0 && me.Hero.Damage == 0, "Deathrattle: 3 damage to a random enemy");
            var back = me.BoardZone.Where(m => m.Card.Id == "RLK_551").ToArray();
            Check(back.Length == 1 && back[0].Health == 1 && back[0][GameTag.REBORN] == 0, "Reborn: back with 1 Health");
            hero |= op.Hero.Damage == 3; minion |= theirs.Damage == 3;
        }
        Check(hero && minion, "random");
    }

    private static void GhostlyStrike()
    {
        Stats("RLK_573", 1);
        var g = New(CardClass.ROGUE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti);
        var spell = Core2026Proof.Add(me, "RLK_573");
        Check(CanTarget(me, spell, yeti) && CanTarget(me, spell, op.Hero), "any character");
        int deck = me.DeckZone.Count;
        PlayHeld(g, me, spell, yeti);
        Check(yeti.Damage == 1 && me.HandZone.Count == 0 && me.DeckZone.Count == deck, "1 damage; no Combo: no draw");
        Play(g, me, "RLK_573", op.Hero);
        Check(op.Hero.Damage == 1 && me.HandZone.Count == 1 && me.DeckZone.Count == deck - 1 && op.HandZone.Count == 0, "Combo: and you draw a card");
        var sd = New(CardClass.ROGUE); Summon(sd.Player1, AzureDrake);
        Play(sd, sd.Player1, "RLK_573", sd.Player2.Hero);
        Check(sd.Player2.Hero.Damage == 2, "Spell Damage +1: 2");
    }

    private static void TheSunwell()
    {
        Stats("RLK_590", 9);
        var classes = new HashSet<CardClass>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.MAGE, seed); var me = g.Player1;
            foreach (var id in new[] { Wisp, Yeti, Fireball }) Core2026Proof.Add(me, id);
            var sunwell = Core2026Proof.Add(me, "RLK_590");
            Check(sunwell.Cost == 6, "(1) less for each other card in your hand (3: 6)");
            if (seed == 1)
            {
                RoundTrip(g, "The Sunwell", game =>
                {
                    var p = game.Player1;
                    Core2026Proof.Add(p, Wisp);
                    game.AuraUpdate();
                    Check(At<IPlayable>(game, sunwell).Cost == 5, "4 others: 5");
                });
            }
            var before = me.HandZone.Where(c => c != sunwell).Select(c => c.Id).ToHashSet();
            PlayHeld(g, me, sunwell);
            var added = me.HandZone.Where(c => !before.Contains(c.Id)).Select(c => c.Card).ToArray();
            Check(me.HandZone.Count == 10 && added.Length == 10 - before.Count && added.All(c => c.Type == CardType.SPELL && Pooled(c))
                && g.Player2.HandZone.Count == 0, "fill your hand with random spells");
            foreach (var c in added) classes.Add(c.Class);
        }
        Check(classes.Count > 2 && classes.Any(c => c != CardClass.MAGE && c != CardClass.NEUTRAL), "spells of any class");
        var empty = New(CardClass.MAGE); var only = Core2026Proof.Add(empty.Player1, "RLK_590");
        Check(only.Cost == 9, "alone: 9");
        var full = New(CardClass.MAGE); for (int i = 0; i < 9; i++) Core2026Proof.Add(full.Player1, Wisp);
        var cheap = Core2026Proof.Add(full.Player1, "RLK_590");
        Check(cheap.Cost == 0, "9 others: 0");
    }

    private static void RicochetShot()
    {
        Stats("RLK_818", 1);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var enemies = new ICharacter[] { op.Hero, Summon(op, Golem), Summon(op, Golem), Summon(op, Golem) };
        var mine = Summon(me, Golem);
        Play(g, me, "RLK_818");
        Check(enemies.Count(c => c.Damage == 1) == 3 && Taken(enemies) == 3 && mine.Damage == 0 && me.Hero.Damage == 0, "1 damage to three random enemies");
        var two = New(CardClass.HUNTER); var y = Summon(two.Player2, Golem);
        Play(two, two.Player1, "RLK_818");
        Check(y.Damage == 1 && two.Player2.Hero.Damage == 1, "two enemies: one each");
        var sd = New(CardClass.HUNTER); Summon(sd.Player1, AzureDrake); var z = Summon(sd.Player2, Golem);
        Play(sd, sd.Player1, "RLK_818");
        Check(z.Damage == 2 && sd.Player2.Hero.Damage == 2, "Spell Damage +1: 2 each");
    }

    private static void ScourgeTamer()
    {
        Stats("RLK_821", 1, 1, 2);
        var seen = new HashSet<string>();
        for (int seed = 1; seed <= 4; seed++)
        {
            var g = New(CardClass.HUNTER, seed); var me = g.Player1;
            Play(g, me, "RLK_821");
            var first = Offered(g, me);
            Check(first.Length == 3 && first.All(c => c.Type == CardType.MINION && c.IsRace(Race.BEAST) && Pooled(c)), "Discover the first part: three Beasts");
            int a = me.Choice.Choices[0];
            var firstCard = g.IdEntityDic[a].Card;
            Action<Game> finish = game =>
            {
                var p = game.Player1;
                Pick(game, p, a);
                var second = Offered(game, p);
                Check(second.Length == 3 && second.All(c => c.Type == CardType.MINION && c.IsRace(Race.BEAST) && Pooled(c)), "then the second part: three Beasts");
                int b = p.Choice.Choices[2];
                var secondCard = game.IdEntityDic[b].Card;
                Pick(game, p, b);
                var beast = p.HandZone.Single();
                Check(p.Choice == null && beast.Card.Name == "Zombeast" && beast.Card.IsRace(Race.BEAST)
                    && beast.Card.ATK == firstCard.ATK + secondCard.ATK && beast.Card.Health == firstCard.Health + secondCard.Health
                    && beast.Card.Cost == firstCard.Cost + secondCard.Cost, "a Zombeast of both: their stats and costs added");
            };
            if (seed == 1) RoundTrip(g, "Scourge Tamer", finish); else finish(g);
            seen.Add(firstCard.Id);
        }
        Check(seen.Count > 1, "random offers");
    }

    private static void Shockspitter()
    {
        Stats("RLK_825", 4, 3, 3);
        var g = New(CardClass.HUNTER); var me = g.Player1; var op = g.Player2;
        var golem = Summon(op, Golem);
        var first = Core2026Proof.Add(me, "RLK_825");
        g.AuraUpdate();
        Check(first[GameTag.TAG_SCRIPT_DATA_NUM_1] == 1 && CanTarget(me, first, golem) && CanTarget(me, first, op.Hero), "no hero attack: 1 (shown); any character");
        Play(g, me, WarAxe);
        HeroAttack(g, me, op.Hero);
        End(g);
        Play(g, op, WarAxe); HeroAttack(g, op, me.Hero);
        End(g);
        HeroAttack(g, me, op.Hero);
        var later = Core2026Proof.Add(me, "RLK_825");
        g.AuraUpdate();
        Check(first[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3 && later[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3,
            "two hero attacks of yours: 3 (the opponent's not; attacks before it was drawn count)");
        RoundTrip(g, "Shockspitter", game =>
        {
            PlayHeld(game, game.Player1, At<IPlayable>(game, first), At<Minion>(game, golem));
            Check(At<Minion>(game, golem).Damage == 3, "Battlecry: 3 damage");
        });
        var none = New(CardClass.HUNTER); var y = Summon(none.Player2, Golem);
        Play(none, none.Player1, "RLK_825", y);
        Check(y.Damage == 1, "no attack: 1");
        var sd = New(CardClass.HUNTER); Summon(sd.Player1, AzureDrake); var z = Summon(sd.Player2, Golem);
        Play(sd, sd.Player1, "RLK_825", z);
        Check(z.Damage == 1, "a minion's damage: no Spell Damage");
    }

    private static void ShadowSuffusion()
    {
        Stats("RLK_910", 3);
        bool hero = false, minion = false;
        for (int seed = 1; seed <= 12; seed++)
        {
            var g = New(CardClass.SHAMAN, seed); var me = g.Player1; var op = g.Player2;
            var yeti = Summon(me, Yeti); var croc = Summon(me, Crocolisk); var theirs = Summon(op, Golem);
            Summon(me, AzureDrake);
            Play(g, me, "RLK_910");
            Check(Has(yeti, "RLK_910e") && Has(croc, "RLK_910e") && !Has(theirs, "RLK_910e") && yeti.HasDeathrattle, "your minions get the Deathrattle; not the enemy's");
            if (seed == 1)
            {
                RoundTrip(g, "Shadow Suffusion", game =>
                {
                    Core2026Proof.Kill(game, At<Minion>(game, yeti));
                    Check(Taken(new ICharacter[] { game.Player2.Hero, At<Minion>(game, theirs) }) == 3 && game.Player1.Hero.Damage == 0,
                        "Deathrattle: 3 damage to a random enemy (no Spell Damage)");
                });
                continue;
            }
            Core2026Proof.Kill(g, croc);
            Check(Taken(new ICharacter[] { op.Hero, theirs }) == 3 && yeti.Damage == 0 && me.Hero.Damage == 0, "Deathrattle: 3 damage to a random enemy");
            hero |= op.Hero.Damage == 3; minion |= theirs.Damage == 3;
        }
        Check(hero && minion, "random");
    }

    private static void AmberWhelp()
    {
        Stats("RLK_915", 3, 3, 3);
        var g = New(CardClass.MAGE); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(op, Yeti);
        var alone = Core2026Proof.Add(me, "RLK_915");
        Check(!PoweredUp.IsMet(alone) && !CanTarget(me, alone, yeti), "no Dragon in hand: no glow, no target");
        PlayHeld(g, me, alone);
        Check(yeti.Damage == 0 && op.Hero.Damage == 0 && ((Minion)alone).Card.IsRace(Race.DRAGON), "nothing; a Dragon");
        var d = New(CardClass.MAGE); var p = d.Player1; var q = d.Player2;
        var golem = Summon(q, Golem);
        Core2026Proof.Add(p, AzureDrake);
        var whelp = Core2026Proof.Add(p, "RLK_915");
        Check(PoweredUp.IsMet(whelp) && CanTarget(p, whelp, golem) && CanTarget(p, whelp, q.Hero), "holding a Dragon: it glows; any character");
        PlayHeld(d, p, whelp, golem);
        Check(golem.Damage == 3, "3 damage");
    }

    private static void DaringDrake()
    {
        Stats("RLK_916", 4, 4, 4);
        var g = New(CardClass.PALADIN); var me = g.Player1;
        var alone = (Minion)Play(g, me, "RLK_916");
        Check(alone.IsRush && alone.AttackDamage == 4 && alone.Health == 4 && alone.Card.IsRace(Race.DRAGON), "Rush; no Dragon in hand: 4/4");
        var d = New(CardClass.PALADIN); var p = d.Player1;
        Core2026Proof.Add(p, AzureDrake);
        var drake = Core2026Proof.Add(p, "RLK_916");
        Check(PoweredUp.IsMet(drake), "holding a Dragon: it glows");
        PlayHeld(d, p, drake);
        Check(((Minion)drake).AttackDamage == 5 && ((Minion)drake).Health == 5 && Has(drake, "RLK_916e"), "+1/+1");
    }

    private static void ForQuelThalas()
    {
        Stats("RLK_918", 2);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Yeti);
        var spell = Core2026Proof.Add(me, "RLK_918");
        Check(CanTarget(me, spell, yeti) && !CanTarget(me, spell, theirs) && !CanTarget(me, spell, me.Hero), "a friendly minion only");
        PlayHeld(g, me, spell, yeti);
        Check(yeti.AttackDamage == 7 && me.Hero.AttackDamage == 2 && op.Hero.AttackDamage == 0, "+3 Attack; your hero +2 Attack");
        RoundTrip(g, "For Quel'Thalas!", game =>
        {
            End(game);
            Check(game.Player1.Hero[GameTag.ATK] == 0 && At<Minion>(game, yeti).AttackDamage == 7, "the hero's this turn only; the minion's stays");
        });
    }

    private static void SanguineSoldier()
    {
        Stats("RLK_921", 1, 2, 1);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var soldier = (Minion)Play(g, me, "RLK_921");
        Check(soldier.HasDivineShield && me.Hero.Damage == 2 && op.Hero.Damage == 0, "Divine Shield; Battlecry: 2 damage to your hero");
    }

    private static void SealOfBlood()
    {
        Stats("RLK_922", 3);
        var g = New(CardClass.PALADIN); var me = g.Player1; var op = g.Player2;
        var yeti = Summon(me, Yeti); var theirs = Summon(op, Crocolisk);
        var spell = Core2026Proof.Add(me, "RLK_922");
        Check(CanTarget(me, spell, yeti) && CanTarget(me, spell, theirs) && !CanTarget(me, spell, me.Hero), "any minion");
        PlayHeld(g, me, spell, yeti);
        Check(yeti.AttackDamage == 7 && yeti.Health == 8 && yeti.HasDivineShield && me.Hero.Damage == 3 && op.Hero.Damage == 0,
            "+3/+3 and Divine Shield; 3 damage to your hero");
        Play(g, me, "RLK_922", theirs);
        Check(theirs.AttackDamage == 5 && theirs.Health == 6 && theirs.HasDivineShield && me.Hero.Damage == 6, "an enemy minion too");
        var sd = New(CardClass.PALADIN); var p = sd.Player1; Summon(p, AzureDrake); var y = Summon(p, Yeti);
        Play(sd, p, "RLK_922", y);
        Check(p.Hero.Damage == 4 && y.AttackDamage == 7, "Spell Damage +1: 4 to your hero");
    }

    private static void BloodiedKnight()
    {
        Stats("RLK_926", 3, 4, 5);
        var g = New(CardClass.WARRIOR); var me = g.Player1; var op = g.Player2;
        Play(g, me, "RLK_926");
        RoundTrip(g, "Bloodied Knight", game =>
        {
            End(game);
            Check(game.Player1.Hero.Damage == 2 && game.Player2.Hero.Damage == 0, "your turn ends: 2 damage to your hero");
            End(game);
            Check(game.Player1.Hero.Damage == 2, "not when their turn ends");
        });
    }
}
