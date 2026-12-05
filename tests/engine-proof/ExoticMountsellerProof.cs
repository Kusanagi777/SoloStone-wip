using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.RandomPools;
using static Core2026Proof;

// DAL_774 Exotic Mountseller: "Whenever you cast a spell, summon a random 3-Cost Beast." It used to summon any 3-Cost minion.
internal static class ExoticMountsellerProof
{
    // The match pools (Standard and Wild policy) and the frozen lists a Dungeon Run match (FT_WILD) and a legacy Standard
    // replay read.
    private static readonly (string Name, FormatType Format, GenerationFormat Pool, bool Legacy)[] Pools =
    {
        ("standard", FormatType.FT_WILD, GenerationFormat.Standard, false),
        ("wild", FormatType.FT_WILD, GenerationFormat.Wild, false),
        ("legacy-wild", FormatType.FT_WILD, GenerationFormat.Standard, true),
        ("legacy-standard", FormatType.FT_STANDARD, GenerationFormat.Standard, true),
    };

    [GroupProof("exotic-mountseller")]
    internal static void SummonsThreeCostBeasts()
    {
        foreach (var config in Pools)
        {
            string label = " (" + config.Name + ")";
            bool IsBeast(Card card) => config.Legacy ? card.IsRaceForLegacyRandomPool(Race.BEAST) : card.IsRace(Race.BEAST);
            // The bucket holds Beasts and other minions, so a cost-only roll would show here.
            var bucket = MatchRandomPool.For(Make(1, config), PoolDestination.Summon);
            Core2026Proof.Check(bucket.Legacy == config.Legacy, "pool mode" + label);
            Core2026Proof.Check(bucket.TryMinionsOfCost(3, out var ofCost) && ofCost.Any(IsBeast) && ofCost.Any(c => !IsBeast(c)),
                "the 3-Cost summon bucket holds Beasts and non-Beasts" + label);

            var summoned = new List<string>();
            for (int seed = 1; seed <= 12; seed++)
            {
                var game = Make(seed, config);
                var seller = Play(game, game.Player1, "DAL_774");
                var loaded = Game.LoadSnapshot(game.SaveSnapshot());
                foreach (var g in new[] { game, loaded })
                {
                    var owner = g.Player1;
                    for (int cast = 0; cast < 6; cast++)
                    {
                        int before = owner.BoardZone.Count;
                        Play(g, owner, "GAME_005");
                        Core2026Proof.Check(owner.BoardZone.Count == before + 1, "DAL_774 summons one minion per spell" + label);
                        var minion = (Minion)owner.BoardZone[owner.BoardZone.Count - 1];
                        Core2026Proof.Check(minion.Card.Cost == 3 && IsBeast(minion.Card),
                            "DAL_774 summon " + minion.Card.Id + " is a 3-Cost Beast" + label);
                        Core2026Proof.Check(ofCost.Contains(minion.Card), "DAL_774 summon " + minion.Card.Id + " is in the match pool" + label);
                        summoned.Add(minion.Card.Id);
                    }
                    Play(g, owner, "GAME_005");
                    Core2026Proof.Check(owner.BoardZone.Count == 7, "DAL_774 summons nothing on a full board" + label);
                }
                Core2026Proof.Check(game.IdEntityDic[seller.Id].Card.Id == "DAL_774", "Mountseller stays on board" + label);
                Core2026Proof.Check(HsSim.Canonical.State(game) == HsSim.Canonical.State(loaded), "snapshot replays the same summons" + label);
            }
            Core2026Proof.Check(summoned.Distinct().Count() > 1, "DAL_774 rolls more than one Beast" + label);
        }
        Console.WriteLine("PASS Exotic Mountseller: 3-Cost Beasts only, Standard/Wild match pools and frozen lists, snapshot round trip, full board");
    }

    private static Game Make(int seed, (string Name, FormatType Format, GenerationFormat Pool, bool Legacy) config)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false,
            SkipMulligan = true, History = true, Logging = false, FormatType = config.Format, PoolFormat = config.Pool,
            RunPoolsLegacy = config.Legacy,
            Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        game.StartGame();
        foreach (var p in new[] { game.Player1, game.Player2 })
        {
            foreach (var card in p.HandZone.ToArray()) { p.HandZone.Remove(card); p.SetasideZone.Add(card); }
            p.BaseMana = 10;
        }
        return game;
    }
}
