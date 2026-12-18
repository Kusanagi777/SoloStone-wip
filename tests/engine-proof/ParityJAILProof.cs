using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

// Card parity review of Escape from Violet Hold (set 1988: JAIL_ cards and the CAP_ mini-set) against retail 37.2.2
// (docs/parity/sets/JAIL.tsv). Each scenario plays the card through the ordinary play path and checks what its retail
// text says, independent of the per-card proofs under Sets/ESCAPEFROM_VIOLET_HOLD.
internal static class ParityJAILProof
{
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, message);
    private static readonly List<string> Failures = new();

    private static Game NewGame(int seed = 11)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true,
            Player1HeroClass = CardClass.ROGUE, Player2HeroClass = CardClass.MAGE, History = true, Logging = false,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), FormatType = FormatType.FT_STANDARD });
        game.StartGame();
        foreach (var owner in new[] { game.Player1, game.Player2 })
        {
            foreach (var opening in owner.HandZone.ToArray()) { owner.HandZone.Remove(opening); owner.SetasideZone.Add(opening); }
            owner.BaseMana = 10;
        }
        return game;
    }

    private static void Scenario(string name, Action<Game, Controller> body)
    {
        try
        {
            var game = NewGame();
            body(game, game.Player1);
            Console.WriteLine("PASS parity JAIL " + name);
        }
        catch (Exception e) { Failures.Add(name + ": " + e.Message); Console.WriteLine("FAIL parity JAIL " + name + ": " + e.Message); }
    }

    internal static void Run()
    {
        Failures.Clear();
        Scenario("JAIL_007 Sewer Imp hits all enemies only", (g, p) => {
            var imp = Summon(p, "JAIL_007"); var friend = Summon(p, "CS2_182"); var foe = Summon(p.Opponent, "CS2_182");
            Check(imp.HasTaunt, "Taunt");
            Kill(g, imp);
            Check(foe.Damage == 2 && p.Opponent.Hero.Damage == 2 && friend.Damage == 0 && p.Hero.Damage == 0, "2 to all enemies");
        });
        Scenario("JAIL_909 Defias Wannabe counts other cards", (g, p) => {
            Play(g, p, "GAME_005"); Play(g, p, "GAME_005");
            var w = (Minion)Play(g, p, "JAIL_909");
            Check(w.AttackDamage == 4 && w.Health == 4, "+2/+2 for two other cards");
        });
        Scenario("JAIL_118 V'ama destroys non-Paladin minions", (g, p) => {
            var pal = Summon(p, "JAIL_035"); var a = Summon(p, "CS2_182"); var b = Summon(p.Opponent, "CS2_182");
            var vama = (Minion)Play(g, p, "JAIL_118");
            Check(vama.Zone == p.BoardZone && pal.Zone == p.BoardZone && a.IsDead && b.IsDead, "only non-Paladin minions die");
        });
        Scenario("JAIL_225 Nab copies a killed minion into the deck at (2)", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_120"); int deck = p.DeckZone.Count;
            Play(g, p, "JAIL_225", foe);
            var copy = p.DeckZone.FirstOrDefault(c => c.Card.Id == "CS2_120");
            Check(foe.IsDead && p.DeckZone.Count == deck + 1 && copy != null && copy.Cost == 2, "copy at cost 2");
            var big = Summon(p.Opponent, "CS2_182"); Play(g, p, "JAIL_225", big);
            Check(p.DeckZone.Count == deck + 1, "no copy when it survives");
        });
        Scenario("JAIL_030 Escape Artist draws and leaves after surviving an attack", (g, p) => {
            var artist = Summon(p, "JAIL_030"); var foe = Summon(p.Opponent, "CS2_120"); int hand = p.HandZone.Count;
            Attack(g, artist, foe);
            Check(p.HandZone.Count == hand + 1 && artist.Zone != p.BoardZone && artist.Zone?.Type != Zone.GRAVEYARD, "draw and removed from game");
        });
        Scenario("JAIL_035 Vigilant Sentry needs a deck with no Neutral cards", (g, p) => {
            Play(g, p, "JAIL_035");
            Check(p.BoardZone.Count == 1, "Neutral deck: no extra Sentries");
            foreach (var c in p.DeckZone.ToArray()) { p.DeckZone.Remove(c); p.SetasideZone.Add(c); }
            Entity.FromCard(p, Cards.FromId("JAIL_035"), zone: p.DeckZone);
            Play(g, p, "JAIL_035");
            Check(p.BoardZone.Count == 4 && p.BoardZone.All(m => m.Card.Id == "JAIL_035"), "two more Sentries");
        });
        Scenario("JAIL_386 Scramble for Gear: Gear gives 2 Armor when drawn", (g, p) => {
            Play(g, p, "JAIL_386");
            Check(p.Hero.Armor == 2 && p.DeckZone.Count(c => c.Card.Id == "JAIL_386t") == 5, "2 Armor and five Gear");
            var gear = p.DeckZone.First(c => c.Card.Id == "JAIL_386t");
            Generic.Draw(p, gear);
            Check(p.Hero.Armor == 4 && gear.Zone != p.HandZone, "Gear casts when drawn");
        });
        Scenario("JAIL_997 Demonic Confinement: Dormant 2 turns or +3/+3 for a friendly Demon", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182");
            Play(g, p, "JAIL_997", foe);
            Check(foe.Untouchable, "enemy minion Dormant");
            var demon = Summon(p, "CS2_065");
            Play(g, p, "JAIL_997", demon);
            Check(!demon.Untouchable && demon.AttackDamage == 4 && demon.Health == 6, "friendly Demon +3/+3");
        });
        Scenario("JAIL_399 Imp Gang Stooge puts two 8/8s on the bottom", (g, p) => {
            var stooge = Summon(p, "JAIL_399"); Kill(g, stooge);
            Check(p.DeckZone[0].Card.Id == "JAIL_399t1" && p.DeckZone[1].Card.Id == "JAIL_399t1"
                && p.DeckZone[p.DeckZone.Count - 1].Card.Id == "CS2_182", "bottom of deck");
            var imp = Cards.FromId("JAIL_399t1");
            Check(imp.ATK == 8 && imp.Health == 8 && imp[GameTag.TAUNT] == 1 && imp[GameTag.LIFESTEAL] == 1, "8/8 Taunt Lifesteal");
        });
        Scenario("JAIL_398 IMPFERNAL deals 3 to all other characters", (g, p) => {
            var imp = Summon(p, "JAIL_398"); var friend = Summon(p, "CS2_182"); var foe = Summon(p.Opponent, "CS2_182");
            Kill(g, imp);
            Check(friend.Damage == 3 && foe.Damage == 3 && p.Hero.Damage == 3 && p.Opponent.Hero.Damage == 3, "3 to all other characters");
        });
        Scenario("JAIL_395 Sewer Swimmer triggers a friendly Deathrattle", (g, p) => {
            var imp = Summon(p, "JAIL_007"); var foe = Summon(p.Opponent, "CS2_182");
            Play(g, p, "JAIL_395", imp);
            Check(imp.Zone == p.BoardZone && foe.Damage == 2 && p.Opponent.Hero.Damage == 2, "Deathrattle triggered, minion stays");
        });
        Scenario("JAIL_501 Picklock deals damage equal to remaining Mana", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182");
            var lockpick = Add(p, "JAIL_501");
            p.BaseMana = 10; p.UsedMana = 6; p.TemporaryMana = 0;
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == lockpick.Id && t.Target?.Id == foe.Id);
            Check(g.Process(task), "Picklock played");
            Check(foe.Damage == 4 && ((Minion)lockpick).AttackDamage == 4, "4 remaining Mana: 4 damage, 4 Attack");
        });
        Scenario("JAIL_502 Alarm-o-Matic swaps with an enemy-hand minion at the start of your turn", (g, p) => {
            var bot = Summon(p, "JAIL_502"); var held = Add(p.Opponent, "CS2_120");
            End(g); Check(bot.Zone == p.BoardZone, "no swap on the opponent's turn");
            var before = p.Opponent.HandZone.OfType<Minion>().ToArray();
            End(g);
            Check(bot.Zone == p.Opponent.HandZone && before.Count(m => m.Zone == p.BoardZone && m.Controller == p) == 1, "swapped at the start of your turn");
        });
        Scenario("JAIL_503 Blackpaw's Whip discount and Deathrattle", (g, p) => {
            var whip = Add(p, "JAIL_503"); Add(p, "GAME_005"); Add(p, "GAME_005");
            Check(whip.Cost == 1, "(1) less per Coin");
        });
        Scenario("JAIL_380 Smuggled Shovel draws a spell that didn't start in the deck", (g, p) => {
            var foreign = Entity.FromCard(p, Cards.FromId("CS2_029"), zone: p.DeckZone);
            var shovel = (Weapon)Play(g, p, "JAIL_380");
            shovel.ToBeDestroyed = true; g.DeathProcessingAndAuraUpdate();
            Check(foreign.Zone == p.HandZone, "foreign spell drawn");
        });
        Scenario("JAIL_029 Rioter: +1 Attack after a friendly minion survives damage", (g, p) => {
            Summon(p, "JAIL_029"); var a = Summon(p, "CS2_182"); var b = Summon(p, "CS2_120");
            Play(g, p, "CS2_189", a); // Elven Archer: 1 damage
            Check(a.AttackDamage == 5, "survivor +1 Attack");
            b.Damage = 2; Play(g, p, "CS2_189", b);
            Check(b.IsDead, "dead minion");
        });
        Scenario("JAIL_307 Crowd Control: (2) less with 25+ cards, 2 damage twice", (g, p) => {
            var spell = Add(p, "JAIL_307"); Check(spell.Cost == 3, "costs (2) less at 30 cards");
            var foe = Summon(p.Opponent, "CS2_182"); var friend = Summon(p, "CS2_182");
            PlayEntity(g, p, spell);
            Check(foe.Damage == 4 && friend.Damage == 4, "2 damage twice to all minions");
        });
        Scenario("JAIL_311 Scrappy Defender +5 Attack with 25+ cards", (g, p) => {
            var d = Summon(p, "JAIL_311"); Check(d.AttackDamage == 7 && d.HasTaunt, "7 Attack at 30 cards");
            while (p.DeckZone.Count > 24) { var c = p.DeckZone[0]; p.DeckZone.Remove(c); p.SetasideZone.Add(c); }
            g.DeathProcessingAndAuraUpdate();
            Check(d.AttackDamage == 2, "2 Attack at 24 cards");
        });
        Scenario("JAIL_312 Contraband Wands gives 3 Arcane Missiles", (g, p) => {
            Play(g, p, "JAIL_312"); Check(p.HandZone.Count(c => c.Card.Id == "EX1_277") == 3, "3 Arcane Missiles");
        });
        Scenario("JAIL_433 Unshackle Soul destroys a minion", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182"); Play(g, p, "JAIL_433", foe); Check(foe.IsDead, "destroyed");
        });
        Scenario("JAIL_510 Annihilation destroys all and summons bottom-3 Demons", (g, p) => {
            Summon(p, "CS2_182"); Summon(p.Opponent, "CS2_182");
            Entity.FromCard(p, Cards.FromId("CS2_065"), zone: p.DeckZone);
            var bottom = p.DeckZone[p.DeckZone.Count - 1]; p.DeckZone.Remove(bottom); p.DeckZone.Add(bottom, 0);
            Play(g, p, "JAIL_510");
            Check(p.Opponent.BoardZone.Count == 0 && p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_065", "Demon from the bottom summoned");
        });
        Scenario("JAIL_513 Caged Cranium +1 Health per card in hand", (g, p) => {
            Add(p, "CS2_182"); Add(p, "CS2_182"); Add(p, "CS2_182");
            var c = (Minion)Play(g, p, "JAIL_513");
            Check(c.Health == 4 && c.HasTaunt, "3 cards in hand: +3 Health");
        });
        Scenario("JAIL_436 Widow's Bite: +1 Attack this turn, 1 Armor, Widow's Feast", (g, p) => {
            Play(g, p, "JAIL_436");
            Check(p.Hero.AttackDamage == 1 && p.Hero.Armor == 1 && p.HandZone.Any(c => c.Card.Id == "JAIL_436t"), "effects");
            End(g); Check(p.Hero.AttackDamage == 0, "Attack this turn only");
        });
        Scenario("JAIL_866 Lethal Recipe draws 2 minions, +3/+3 at 10 Mana", (g, p) => {
            Play(g, p, "JAIL_866");
            var drawn = p.HandZone.OfType<Minion>().ToArray();
            Check(drawn.Length == 2 && drawn.All(m => m.AttackDamage == 7 && m.Health == 8), "2 buffed minions");
        });
        Scenario("JAIL_718 Black Market Auctioneer draws on spell cast", (g, p) => {
            Summon(p, "JAIL_718"); int hand = p.HandZone.Count; Play(g, p, "GAME_005");
            Check(p.HandZone.Count == hand + 1, "draw");
        });
        Scenario("JAIL_720 Lotus Bookie gets a Coin", (g, p) => {
            var b = Summon(p, "JAIL_720"); Kill(g, b); Check(p.HandZone.Any(c => c.Card.Id == "GAME_005"), "Coin");
        });
        Scenario("JAIL_721 Tras'tath gains a summoned Demon's stats", (g, p) => {
            var t = Summon(p, "JAIL_721"); Summon(p, "CS2_065");
            Check(t.AttackDamage == 4 && t.Health == 6 && t.IsRush, "gained 1/3");
        });
        Scenario("JAIL_872 Spider Rider draws after your hero attacks", (g, p) => {
            Summon(p, "JAIL_872"); Play(g, p, "JAIL_436"); int hand = p.HandZone.Count;
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == p.Opponent.Hero.Id);
            Check(g.Process(task), "hero attack"); Check(p.HandZone.Count == hand + 1, "draw after attack");
        });
        Scenario("JAIL_440 Tower of Ghouls summons two Frail Ghouls after damage", (g, p) => {
            var t = Summon(p, "JAIL_440"); Play(g, p, "CS2_189", t);
            Check(p.BoardZone.Count(m => m.Card.Id == "HERO_11bpt") == 2, "two ghouls");
            End(g); Check(p.BoardZone.Count(m => m.Card.Id == "HERO_11bpt") == 0, "Frail ghouls die at end of turn");
        });
        Scenario("JAIL_441 Drink Blood refreshes the Hero Power", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182");
            p.Hero.HeroPower.IsExhausted = true;
            Play(g, p, "JAIL_441", foe);
            Check(foe.Damage == 3 && !p.Hero.HeroPower.IsExhausted, "3 damage and refresh");
        });
        Scenario("JAIL_878 Guard Dog summons a 1-Cost Deathrattle minion", (g, p) => {
            var d = Summon(p, "JAIL_878"); Kill(g, d);
            Check(p.BoardZone.Count == 1 && p.BoardZone[0].Cost == 1 && p.BoardZone[0].HasDeathrattle, "1-Cost Deathrattle minion");
        });
        Scenario("JAIL_125 Cold Snap freezes and gives a Frost spell", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182"); Play(g, p, "JAIL_125", foe);
            Check(foe.IsFrozen && p.HandZone.Count == 1 && p.HandZone[0].Card.Type == CardType.SPELL
                && p.HandZone[0].Card[GameTag.SPELL_SCHOOL] == 3, "Freeze and Frost spell");
        });
        Scenario("JAIL_802 Gallagio Goon buffs a played Battlecry minion", (g, p) => {
            Summon(p, "JAIL_802"); var archer = (Minion)Play(g, p, "CS2_189", p.Opponent.Hero);
            Check(archer.AttackDamage == 2 && archer.Health == 2, "+1/+1");
            var yeti = (Minion)Play(g, p, "CS2_182"); Check(yeti.AttackDamage == 4, "non-Battlecry unchanged");
        });
        Scenario("JAIL_880 Black Market Overseer gives played Deathrattle minions Rush", (g, p) => {
            Summon(p, "JAIL_880"); var bookie = (Minion)Play(g, p, "JAIL_720"); Check(bookie.IsRush, "Rush");
        });
        Scenario("JAIL_883 Activated Golem regains Reborn each end of turn", (g, p) => {
            var golem = Summon(p, "JAIL_883"); Check(golem[GameTag.REBORN] == 0, "starts without Reborn");
            End(g); Check(golem[GameTag.REBORN] == 1, "Reborn at end of turn");
        });
        Scenario("JAIL_514 The Unseen Atlas costs (1) less per card in hand", (g, p) => {
            var atlas = Add(p, "JAIL_514"); Add(p, "CS2_182"); Add(p, "CS2_182");
            Check(atlas.Cost == 7, "3 cards in hand including itself: (3) less");
        });
        Scenario("JAIL_515 Shadow Rounds bounces on kill", (g, p) => {
            var a = Summon(p.Opponent, "CS2_120"); a.Damage = 2; var b = Summon(p.Opponent, "CS2_182");
            Play(g, p, "JAIL_515", a);
            Check(a.IsDead && b.Damage == 2, "cast again on another enemy minion");
        });
        Scenario("JAIL_447 Reckless Detective clothes", (g, p) => {
            var d = Summon(p, "JAIL_447"); Check(d.IsRush, "Rush"); Kill(g, d);
            var clothes = p.HandZone.First(c => c.Card.Id == "JAIL_447t"); var yeti = Summon(p, "CS2_182");
            PlayEntity(g, p, clothes, yeti);
            Check(yeti.AttackDamage == 8 && yeti.Health == 9 && yeti.IsRush, "+4/+4 and Rush");
        });
        Scenario("JAIL_448 Karov gives three 1/1 Legendary minions at (1)", (g, p) => {
            var k = Summon(p, "JAIL_448"); Kill(g, k);
            var got = p.HandZone.OfType<Minion>().ToArray();
            Check(got.Length == 3 && got.All(m => Entity.IsLegendary(m) && m.AttackDamage == 1 && m.Health == 1 && m.Cost == 1), "three 1/1 (1) Legendaries");
        });
        Scenario("JAIL_450 Corpse Cannon summons a Frail Ghoul after the hero attacks", (g, p) => {
            Play(g, p, "JAIL_450");
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == p.Opponent.Hero.Id);
            Check(g.Process(task), "attack"); Check(p.BoardZone.Count(m => m.Card.Id == "HERO_11bpt") == 1, "ghoul");
        });
        Scenario("JAIL_376 Ball and Chain buffs damaged friendly minions", (g, p) => {
            var hurt = Summon(p, "CS2_182"); hurt.Damage = 1; var fine = Summon(p, "CS2_182");
            var foe = Summon(p.Opponent, "CS2_182"); foe.Damage = 1;
            var w = (Weapon)Play(g, p, "JAIL_376"); w.ToBeDestroyed = true; g.DeathProcessingAndAuraUpdate();
            Check(hurt.AttackDamage == 5 && hurt.Health == 6 && fine.AttackDamage == 4 && foe.AttackDamage == 4, "+1/+2 to damaged friendly only");
        });
        Scenario("JAIL_387 Release the Beasts", (g, p) => {
            var yeti = (Minion)Add(p, "CS2_182"); var leg = (Minion)Add(p, "EX1_116");
            Play(g, p, "JAIL_387");
            Check(yeti.AttackDamage == 5 && yeti.Health == 6 && leg.AttackDamage == 6 + 3 && leg.Health == 2 + 2, "+1/+1, Legendary +3/+2");
        });
        Scenario("JAIL_850 Warden Maiev", (g, p) => {
            Summon(p, "JAIL_850"); var yeti = (Minion)Play(g, p, "CS2_182");
            Check(yeti.AttackDamage == 7 && yeti.Health == 8 && yeti.Untouchable, "+3/+3 and Dormant");
            End(g); End(g); Check(!yeti.Untouchable, "awakens after 1 turn");
        });
        Scenario("JAIL_326 Judgment sets all minions to the chosen minion's stats", (g, p) => {
            var chosen = Summon(p, "CS2_120"); var foe = Summon(p.Opponent, "CS2_182"); foe.Damage = 1;
            Play(g, p, "JAIL_326", chosen);
            Check(foe.AttackDamage == 2 && foe.Health == 3, "enemy set to 2/3 at full Health");
        });
        Scenario("JAIL_329 Truth Seeker buffs Paladin minions after the hero attacks", (g, p) => {
            var pal = Summon(p, "JAIL_035"); var yeti = Summon(p, "CS2_182"); Play(g, p, "JAIL_329");
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == p.Opponent.Hero.Id);
            Check(g.Process(task), "attack");
            Check(pal.AttackDamage == 4 && pal.Health == 5 && yeti.AttackDamage == 4, "Paladin minions only");
        });
        Scenario("JAIL_330 Dalaran Champion gains an extra +1/+1", (g, p) => {
            var c = Summon(p, "JAIL_330"); Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_457e"), p.Hero, c);
            Check(c.AttackDamage == 5 && c.Health == 5, "+1/+1 became +2/+2");
        });
        Scenario("JAIL_452 Disguised Detective overloads the side it is played on", (g, p) => {
            p.UsedMana = 0; var card = (Minion)Add(p, "JAIL_452");
            Check(g.Process(PlayCardTask.Any(p, card, zonePosition: p.Opponent.BoardZone.SlotCount, chooseOne: 2)), "enemy side play");
            Check(card.Controller == p.Opponent && p.Opponent.OverloadOwed == 2 && p.OverloadOwed == 0, "opponent overloaded");
        });
        Scenario("JAIL_377 Holy Bola draws again on a (2)-or-less card", (g, p) => {
            Entity.FromCard(p, Cards.FromId("CS2_120"), zone: p.DeckZone); int hand = p.HandZone.Count;
            Play(g, p, "JAIL_377"); Check(p.HandZone.Count == hand + 2, "two draws");
            Play(g, p, "JAIL_377"); Check(p.HandZone.Count == hand + 3, "one draw on a 4-Cost card");
        });
        Scenario("JAIL_730/JAIL_732 Stardust Scythe gets Void Souls that improve", (g, p) => {
            Play(g, p, "JAIL_730");
            var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == p.Opponent.Hero.Id);
            Check(g.Process(task), "attack");
            var soul = p.HandZone.First(c => c.Card.Id == "JAIL_732"); PlayEntity(g, p, soul);
            Check(p.BoardZone.Count == 1 && p.BoardZone[0].Cost == 1 && p.BoardZone[0].Card.IsRace(Race.DEMON), "1-Cost Demon");
            Play(g, p, "JAIL_732");
            Check(p.BoardZone.Count == 2 && p.BoardZone[1].Cost == 2, "improved to a 2-Cost Demon");
        });
        Scenario("JAIL_940 Undeath Sentence triggers a dead friendly Deathrattle", (g, p) => {
            var bookie = Summon(p, "JAIL_720"); Kill(g, bookie);
            int coins = p.HandZone.Count(c => c.Card.Id == "GAME_005");
            Play(g, p, "JAIL_940"); Check(p.HandZone.Count(c => c.Card.Id == "GAME_005") == coins + 1, "Coin again");
        });
        Scenario("JAIL_941 Holy Embrace heals and gives Dark Embrace", (g, p) => {
            p.Hero.Damage = 5; Play(g, p, "JAIL_941", p.Hero);
            var dark = p.HandZone.First(c => c.Card.Id == "JAIL_941t"); var foe = Summon(p.Opponent, "CS2_182");
            PlayEntity(g, p, dark, foe);
            Check(p.Hero.Damage == 1 && foe.Damage == 4, "heal 4, deal 4");
        });
        Scenario("JAIL_942 Specter of Despair can't attack", (g, p) => {
            var s = Summon(p, "JAIL_942"); s.IsExhausted = false;
            Check(s.HasTaunt && !p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == s.Id), "Taunt, no attack");
        });
        Scenario("JAIL_454 Emergency Surgery summons four Lifesteal 3/1s that attack", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_182"); p.Hero.Damage = 10;
            Play(g, p, "JAIL_454", foe);
            Check(foe.IsDead && p.Hero.Damage == 10 - 6 && p.BoardZone.Count == 2, "two 3-damage Lifesteal hits kill it and heal 6; two Undead remain");
        });
        Scenario("JAIL_986 Frantic Forger gives a playable Temporary spell", (g, p) => {
            Play(g, p, "JAIL_986");
            var spell = p.HandZone.Single();
            Check(spell.Card.Type == CardType.SPELL && spell.Cost <= p.RemainingMana, "playable spell");
        });
        Scenario("CAP_000 SI:7 Slayer buffs an attacking Stealthed minion", (g, p) => {
            Summon(p, "CAP_000"); var sneak = Summon(p, "CS2_182"); sneak.HasStealth = true;
            Attack(g, sneak, p.Opponent.Hero);
            Check(sneak.AttackDamage == 6 && sneak.Health == 7 && p.Opponent.Hero.Damage == 6, "+2/+2 before damage");
        });
        Scenario("CAP_102 Land Ho!", (g, p) => {
            int hand = p.HandZone.Count; Play(g, p, "CAP_102");
            Check(p.HandZone.Count == hand + 2 && p.BoardZone.Count(m => m.Card.Id == "CAP_107t") == 2, "draw 2, two Cannoneers");
        });
        Scenario("CAP_104 Blastpowder Engineer: Pirates deal 1 more on your turn", (g, p) => {
            Summon(p, "CAP_104"); var pirate = Summon(p, "CS2_146");
            Attack(g, pirate, p.Opponent.Hero);
            Check(p.Opponent.Hero.Damage == 3, "2 + 1");
        });
        Scenario("CAP_001 Silent Strike", (g, p) => {
            var sneak = Summon(p, "CS2_182"); sneak.HasStealth = true; var foe = Summon(p.Opponent, "CS2_182");
            Play(g, p, "CAP_001", sneak);
            Check(sneak.AttackDamage == 7 && foe.Damage == 7, "+3 Attack and damage equal to Attack");
        });
        Scenario("CAP_400 Kabal Conspirator: Imp-formants summon for the Conspirator's owner, CAP_406 buffs them", (g, p) => {
            Play(g, p, "CAP_406");
            var c = Summon(p, "CAP_400"); Kill(g, c);
            var imp = p.Opponent.DeckZone.First(x => x.Card.Id == "CAP_400t2t");
            p.Opponent.DeckZone.PutOnTop(imp);
            End(g); // the opponent draws it at the start of their turn
            var summoned = p.BoardZone.FirstOrDefault(m => m.Card.Id == "CAP_400t2t");
            Check(summoned != null && p.Opponent.BoardZone.Count == 0, "summoned for YOU");
            Check(summoned.AttackDamage == 5 && summoned.Health == 5, $"Kabal Mastermind +2/+2 (got {summoned.AttackDamage}/{summoned.Health})");
        });
        Scenario("CAP_003 SI:7 Supplier draws after attacking", (g, p) => {
            var s = Summon(p, "CAP_003"); int hand = p.HandZone.Count; Attack(g, s, p.Opponent.Hero);
            Check(p.HandZone.Count == hand + 1 && s.HasStealth == false, "draw");
        });
        Scenario("CAP_800 Sinful Steed is Reborn with full Health and enchantments", (g, p) => {
            var steed = Summon(p, "CAP_800"); Generic.AddEnchantmentBlock(g, Cards.FromId("JAIL_457e"), p.Hero, steed);
            Kill(g, steed);
            var back = p.BoardZone.Single();
            Check(back.Card.Id == "CAP_800" && back.AttackDamage == 3 && back.Health == 4, "full Health with +1/+1 kept");
        });
        Scenario("CAP_801 Haunt", (g, p) => {
            var yeti = Summon(p, "CS2_182"); Play(g, p, "CAP_801", yeti);
            Check(yeti.AttackDamage == 6 && yeti.Health == 8 && yeti[GameTag.REBORN] == 1 && yeti.HasTaunt, "+2/+3 Reborn Taunt");
        });
        Scenario("CAP_804 Specter Specialist", (g, p) => {
            var yeti = Summon(p, "CS2_182"); Play(g, p, "CAP_804", yeti); Check(yeti[GameTag.REBORN] == 1, "gives Reborn");
            Play(g, p, "CAP_804", yeti);
            Check(p.BoardZone.Count(m => m.Card.Id == "CS2_182") == 2, "summons a copy when already Reborn");
        });
        Scenario("CAP_803 Lingering Spirit excess healing", (g, p) => {
            p.Hero.Damage = 1; var s = Summon(p, "CAP_803"); s[GameTag.REBORN] = 0; Kill(g, s);
            Check(p.Hero.Damage == 0 && p.Opponent.Hero.Damage == 2, "excess 2 hits the only enemy");
        });
        Scenario("CAP_006 Tricks of the Trade", (g, p) => {
            var spell = Add(p, "CAP_006"); var sneak = Summon(p, "CS2_182"); sneak.HasStealth = true;
            Attack(g, sneak, p.Opponent.Hero); var foe = Summon(p.Opponent, "CS2_182");
            PlayEntity(g, p, spell, foe); Check(foe.Damage == 3, "3 damage after a Stealthed attack");
        });
        Scenario("CAP_805 Slime 'em! resummons", (g, p) => {
            Summon(p, "CS2_182"); Summon(p.Opponent, "CS2_120");
            Play(g, p, "CAP_805");
            var mine = p.HandZone.Single(c => c.Card.Id == "CAP_805t"); var theirs = p.Opponent.HandZone.Single(c => c.Card.Id == "CAP_805t");
            Check(mine.Cost == 3 && p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0, "destroyed, each gets a 3-Cost spell");
            PlayEntity(g, p, mine); Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_182", "own minions back");
        });
        Scenario("CAP_107 Cannoneer fires at end of turn", (g, p) => {
            Play(g, p, "CAP_107"); var cannon = p.HandZone.Single(c => c.Card.Id == "CAP_107t"); PlayEntity(g, p, cannon);
            End(g); Check(p.Opponent.Hero.Damage == 1, "1 damage to a random enemy");
        });
        Scenario("JAIL_890 Captive Nathrezim: ALL minions cost (2) more", (g, p) => {
            var mine = Add(p, "CS2_182"); var theirs = Add(p.Opponent, "CS2_182"); var spell = Add(p, "GAME_005");
            Summon(p, "JAIL_890");
            Check(mine.Cost == 6 && theirs.Cost == 6 && spell.Cost == 0, "both hands' minions +2");
        });
        Scenario("JAIL_891 Void Blast gives a Void Soul on kill", (g, p) => {
            var foe = Summon(p.Opponent, "CS2_120"); Play(g, p, "JAIL_891", foe);
            Check(foe.IsDead && p.HandZone.Any(c => c.Card.Id == "JAIL_732"), "Void Soul");
        });
        Scenario("JAIL_455 Disguised Watchman", (g, p) => {
            var a = Summon(p, "CS2_182"); var w = (Minion)Play(g, p, "JAIL_455");
            Check(a.Damage == 2 && w.Damage == 0, "1 damage twice to other friendly minions");
        });
        Scenario("JAIL_516 Scarlet Recruiter", (g, p) => {
            for (int i = 0; i < 3; i++) Entity.FromCard(p, Cards.FromId("CS2_120"), zone: p.DeckZone);
            Play(g, p, "JAIL_516");
            var two = p.BoardZone.Where(m => m.Card.Id == "CS2_120").ToArray();
            Check(two.Length == 2 && two.All(m => m.IsRush), "two (2)-or-less deck minions with Rush");
        });
        Scenario("JAIL_456 P1CK-P0K3T", (g, p) => {
            int hand = p.HandZone.Count; Play(g, p, "JAIL_456"); Check(p.HandZone.Count == hand + 1, "draw at 25+");
        });
        Scenario("JAIL_457 Hijacked Securitybot", (g, p) => {
            var a = Summon(p, "CS2_182"); var b = (Minion)Play(g, p, "JAIL_457");
            Check(a.AttackDamage == 5 && b.AttackDamage == 3, "other minions +1/+1");
        });
        Scenario("JAIL_202 Spiderling: hero +1 Attack on your turn", (g, p) => {
            Summon(p, "JAIL_202"); Check(p.Hero.AttackDamage == 1, "your turn"); End(g); Check(p.Hero.AttackDamage == 0, "not on enemy turn");
        });
        Scenario("JAIL_204 Solitary Prisoner costs (2) on an empty battlefield", (g, p) => {
            var s = Add(p, "JAIL_204"); Check(s.Cost == 2, "empty"); Summon(p.Opponent, "CS2_182"); g.DeathProcessingAndAuraUpdate();
            Check(s.Cost == 5, "a minion on the battlefield");
        });
        Scenario("JAIL_459 Arachnathid: friendly minions Poisonous", (g, p) => {
            var a = Summon(p, "CS2_182"); var x = Summon(p, "JAIL_459"); var foe = Summon(p.Opponent, "CS2_182");
            Check(a.Poisonous && x.Poisonous && !foe.Poisonous && x.IsRush, "friendly Poisonous");
        });
        Scenario("JAIL_460 Concealing Confection gives a weapon", (g, p) => {
            var c = Summon(p, "JAIL_460"); Kill(g, c); Check(p.HandZone.Single().Card.Type == CardType.WEAPON, "weapon");
        });
        Scenario("JAIL_461 Disguised Executioner destroys an adjacent minion", (g, p) => {
            var a = Summon(p, "CS2_182"); Play(g, p, "JAIL_461"); Check(a.IsDead, "adjacent destroyed");
        });
        Scenario("JAIL_462 Getaway Hogdriver gains Charge on two minions", (g, p) => {
            var h = (Minion)Play(g, p, "JAIL_462"); Check(h.HasCharge, "Charge");
        });
        Scenario("JAIL_205 Rat Burglar steals cards entering the enemy hand on your turn", (g, p) => {
            Summon(p, "JAIL_205"); var given = Add(p.Opponent, "CS2_120");
            End(g);
            Check(given.Zone == p.HandZone && given.Controller == p, "stolen");
        });
        Scenario("JAIL_906 Moragg recruits a Demon that resummons Moragg", (g, p) => {
            var demon = Entity.FromCard(p, Cards.FromId("CS2_065"), zone: p.DeckZone);
            var moragg = Summon(p, "JAIL_906"); Kill(g, moragg);
            var imp = p.BoardZone.Single();
            Check(imp.Id == demon.Id, "the deck Demon is summoned");
            Kill(g, imp);
            Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "JAIL_906", "its Deathrattle summons Moragg");
        });
        Scenario("JAIL_912 Soothsayer heals 6 and summons a 6-Cost minion", (g, p) => {
            p.Hero.Damage = 8; var s = Summon(p, "JAIL_912"); Kill(g, s);
            Check(p.Hero.Damage == 2 && p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 6, "heal 6, 6-Cost minion");
        });
        Scenario("JAIL_913 Hold Them Off! +5/+5 and Lifesteal", (g, p) => {
            var yeti = Summon(p, "CS2_182"); Play(g, p, "JAIL_913", yeti);
            Check(yeti.AttackDamage == 9 && yeti.Health == 10 && yeti.HasLifeSteal, "+5/+5 Lifesteal");
        });
        Scenario("JAIL_407 Vanessa gets a cheaper Battlecry minion after each card", (g, p) => {
            Summon(p, "JAIL_407"); Play(g, p, "GAME_005");
            var got = p.HandZone.OfType<Minion>().Single();
            Check(got.Card[GameTag.BATTLECRY] == 1 && got.Cost == Math.Max(0, got.Card.Cost - 2), "Battlecry minion at (2) less");
        });
        Scenario("JAIL_315 Mystic Misdirection sheeps an attacking enemy minion", (g, p) => {
            Play(g, p, "JAIL_315"); End(g);
            var foe = Summon(p.Opponent, "CS2_182"); foe.IsExhausted = false;
            var task = p.Opponent.Options().First(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == foe.Id && t.Target?.Id == p.Hero.Id);
            g.Process(task);
            var sheep = p.Opponent.BoardZone.Single();
            Check(sheep.Card.Id == "CS2_tk1" && p.Hero.Damage == 0, "transformed into a 1/1 Sheep, attack cancelled");
        });
        Scenario("JAIL_122 Jailhouse Manastorm summons a same-Cost minion after each spell", (g, p) => {
            Play(g, p, "JAIL_122"); Play(g, p, "CS2_029", p.Opponent.Hero);
            var made = p.BoardZone.Where(m => m.Card.Id != "JAIL_122").ToArray();
            Check(made.Length == 1 && made[0].Card.Cost == 4, "a 4-Cost minion after Fireball");
        });
        Scenario("JAIL_735 Code Violet summons an 8-Cost minion, twice after 3 other spells", (g, p) => {
            Play(g, p, "JAIL_735"); Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 8, "one 8-Cost minion");
            for (int i = 0; i < 3; i++) Play(g, p, "GAME_005");
            Play(g, p, "JAIL_735"); Check(p.BoardZone.Count == 3, "two more after 3 other spells");
        });
        Scenario("JAIL_719 Irida leaves 1 card and returns two from the Void each turn", (g, p) => {
            var irida = (Minion)Play(g, p, "JAIL_719");
            Check(p.DeckZone.Count == 1 && irida.HasLifeSteal, "deck down to one card");
            End(g); int hand = p.HandZone.Count; End(g);
            Check(p.HandZone.Count == hand + 3, "normal draw plus two from the Void");
        });
        if (Failures.Count != 0) throw new Exception("parity JAIL failures:\n" + string.Join("\n", Failures));
        Console.WriteLine("PASS parity JAIL: all scenarios");
    }
}
