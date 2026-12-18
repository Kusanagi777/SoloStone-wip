using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;

// Retail parity review of Reign of the Black Empire (set 1994, BE_ cards) against patch 37.2.2: scenarios for the cards
// whose scripts were checked by running them. Results per card: docs/parity/sets/BE.tsv.
internal static class ParityBEProof
{
    private static int _checks;

    private static void Check(bool condition, string message)
    {
        Core2026Proof.Check(condition, "parity BE: " + message);
        _checks++;
    }

    private static Game Fixture(int seed = 1, CardClass p1 = CardClass.ROGUE, CardClass p2 = CardClass.MAGE)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true,
            Player1HeroClass = p1, Player2HeroClass = p2, History = true, Logging = false,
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

    internal static void Run()
    {
        _checks = 0;
        SeekerOfPreySkipsDyingEnemies();
        ClockworkBoarsAreMechBeasts();
        ShadowDanceHitsOnlyUndamaged();
        CuriousGrimlynxOppositeStats();
        AgentOfNzothCopiesDifferentDeathrattle();
        KronnEveryMinionHits();
        MawmanCultistTaxesBothHands();
        Console.WriteLine("PASS parity BE: " + _checks + " checks");
    }

    // BE_998 "After this takes damage, destroy a random enemy minion.": the pick skips an enemy that is already dying. Cast by
    // the opponent, the area spell wounds the opponent's 2/1 before it reaches Seeker; the trigger destroys the living 7/7.
    // Known gap (docs/parity/sets/BE.tsv): the engine resolves damage triggers after each hit, not after the spell's death
    // phase as retail does, so when Seeker is hit first the pick can land on a minion the same spell kills later.
    private static void SeekerOfPreySkipsDyingEnemies()
    {
        for (int seed = 1; seed <= 8; seed++)
        {
            var g = Fixture(seed); var p = g.Player1; var o = p.Opponent;
            var seeker = Core2026Proof.Summon(p, "BE_998");
            var dying = Core2026Proof.Summon(o, "CS2_168");   // 2/1, dies to the spell
            var survivor = Core2026Proof.Summon(o, "CS2_186"); // 7/7, survives the spell
            Core2026Proof.End(g);
            Core2026Proof.Play(g, o, "CS2_062");              // Hellfire: 3 damage to all characters
            Check(seeker.Zone == p.BoardZone && seeker.Damage == 3, "seed " + seed + ": Seeker took the area damage");
            Check(dying.Zone == o.GraveyardZone, "seed " + seed + ": the 2/1 died to the spell");
            Check(survivor.Zone == o.GraveyardZone, "seed " + seed + ": the trigger destroyed the living 7/7, not the dying 2/1");
        }
    }

    // BE_730 "Summon two 1/1 Mech Beasts with Charge."
    private static void ClockworkBoarsAreMechBeasts()
    {
        var g = Fixture(); var p = g.Player1;
        Core2026Proof.Play(g, p, "BE_730");
        var boars = p.BoardZone.Where(m => m.Card.Id == "BE_730t").ToArray();
        Check(boars.Length == 2, "two Boars summoned");
        Check(boars.All(b => b.IsRace(Race.MECHANICAL) && b.IsRace(Race.BEAST)), "Boars are both Mech and Beast");
        Check(boars.All(b => b.AttackDamage == 1 && b.Health == 1 && b.HasCharge), "1/1 Charge");
    }

    // BE_071 "Deal 1 damage to all undamaged enemies." (heroes too)
    private static void ShadowDanceHitsOnlyUndamaged()
    {
        var g = Fixture(); var p = g.Player1;
        var fresh = Core2026Proof.Summon(p.Opponent, "CS2_186");
        var hurt = Core2026Proof.Summon(p.Opponent, "CS2_186"); hurt.Damage = 2;
        var friend = Core2026Proof.Summon(p, "CS2_186");
        Core2026Proof.Play(g, p, "BE_071");
        Check(fresh.Damage == 1 && hurt.Damage == 2 && friend.Damage == 0, "undamaged enemy minion hit, damaged one and friend skipped");
        Check(p.Opponent.Hero.Damage == 1, "undamaged enemy hero hit");
        Core2026Proof.Play(g, p, "BE_071");
        Check(p.Opponent.Hero.Damage == 1 && fresh.Damage == 1, "second cast skips now-damaged enemies");
    }

    // BE_850t "Summon a {0}/{1} Beast with Rush. (It has the opposite stats of this minion!)"
    private static void CuriousGrimlynxOppositeStats()
    {
        var g = Fixture(); var p = g.Player1;
        var lynx = (Minion)Core2026Proof.Add(p, "BE_850t");
        Generic.AddEnchantmentBlock(g, Cards.FromId("BE_560e"), lynx, lynx); // +4/+4 in hand: 6/9
        Core2026Proof.PlayEntity(g, p, lynx);
        var beast = p.BoardZone.Single(m => m.Card.Id == "BE_850");
        Check(beast.AttackDamage == lynx.Health && beast.Health == lynx.AttackDamage && beast.IsRush, "Beast has the swapped current stats with Rush");
        Check(beast.ZonePosition == lynx.ZonePosition + 1, "Beast summoned to the right");
    }

    // BE_541 "Deathrattle: Get a copy of a random different Deathrattle minion in your hand."
    private static void AgentOfNzothCopiesDifferentDeathrattle()
    {
        var g = Fixture(); var p = g.Player1;
        var agent = Core2026Proof.Summon(p, "BE_541");
        Core2026Proof.Add(p, "BE_541");          // another Agent: not "different"
        Core2026Proof.Add(p, "CS2_182");         // no Deathrattle
        Core2026Proof.Add(p, "BE_859");          // Foraging Slyvern: Deathrattle minion
        Core2026Proof.Kill(g, agent);
        Check(p.HandZone.Count(c => c.Card.Id == "BE_859") == 2 && p.HandZone.Count(c => c.Card.Id == "BE_541") == 1,
            "copied the other Deathrattle minion, never another Agent");
    }

    // BE_732 "Battlecry: All your minions deal damage equal to their Attack to a random enemy." (itself included)
    private static void KronnEveryMinionHits()
    {
        var g = Fixture(); var p = g.Player1;
        Core2026Proof.Summon(p, "CS2_182");      // 4/5
        Core2026Proof.Play(g, p, "BE_732");      // 6/6
        Check(p.Opponent.Hero.Damage == 10, "4 + 6 damage to the only enemy, Kronn included");
    }

    // BE_729 "ALL spells cost (1) more." (both hands, minions untouched)
    private static void MawmanCultistTaxesBothHands()
    {
        var g = Fixture(); var p = g.Player1;
        var mine = Core2026Proof.Add(p, "CS2_062"); var theirs = Core2026Proof.Add(p.Opponent, "CS2_062");
        var minion = Core2026Proof.Add(p, "CS2_182");
        Core2026Proof.Summon(p, "BE_729");
        Check(mine.Cost == 4 && theirs.Cost == 4 && minion.Cost == 4, "both players' spells cost one more (Hellfire 3 to 4), the 4-Cost minion does not");
    }
}
