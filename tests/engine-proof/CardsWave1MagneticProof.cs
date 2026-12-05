using SabberStoneCore.CardSets.Client;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using SabberStoneCore.Tasks.SimpleTasks;
using static Wave2Play;

// Wave 1's Magnetic reprints (Reprints.ApplyAdded) magnetize as their originals. A reprint shares its original's MagneticTask, which
// once looked up the reprint's own id plus "e" (CORE_BOT_312e), a row that does not exist, and threw. Each reprint is played on
// the left of a Mech beside its original in the same match: the same enchantment row (the original's, the one the reprint's tag
// 2787 names), the same keywords and Deathrattle on the Mech, the reprint's own numbers (its row), and a clone and snapshot round
// trip of the magnetized Mech. Every card whose power is a MagneticTask magnetizes, with the row its tag 2787 names where it has one.
internal static class CardsWave1MagneticProof
{
    private static readonly (string Reprint, string Original)[] Pairs =
    {
        ("CORE_BOT_020", "BOT_020"), ("CORE_BOT_021", "BOT_021"), ("CORE_BOT_312", "BOT_312"), ("CORE_BOT_548", "BOT_548"),
        ("CORE_BOT_563", "BOT_563"),
    };

    private const string SpiderTank = "GVG_044"; // 3/4 Mech, no keyword
    private const GameTag MagneticEnchantment = (GameTag)2787; // the row's Magnetic enchantment (dbf)

    private static void Check(bool condition, string message) => Wave2Play.Check(condition, message);

    [GroupProof("cards-wave1-magnetic")]
    internal static void Run()
    {
        var magnetic = Cards.All.Where(c => c.Power?.PowerTask is MagneticTask).Select(c => c.Id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        Check(Pairs.All(p => AddedCards.WaveOf(p.Reprint) == 1 && Reprints.ByDbfId.GetValueOrDefault(Cards.FromId(p.Reprint).AssetId) == Cards.FromId(p.Original).AssetId),
            "the five are wave-1 reprints of their originals");
        Check(Pairs.All(p => ReferenceEquals(Cards.FromId(p.Reprint).Power, Cards.FromId(p.Original).Power) && Cards.FromId(p.Reprint).Modular),
            "each shares its original's power and is Magnetic");
        // The reprints of a MagneticTask card are exactly these five (the Core 2026 reprints have none).
        var reprints = magnetic.Where(id => Reprints.ByDbfId.ContainsKey(Cards.FromId(id).AssetId)).ToArray();
        Check(reprints.SequenceEqual(Pairs.Select(p => p.Reprint).OrderBy(id => id, StringComparer.Ordinal)),
            "MagneticTask reprints: " + string.Join(",", reprints));
        // Cards wave 4 adds five TITANS Magnetic Mechs (TTN_077, TTN_471, TTN_734, TTN_852, TTN_921); its Sparkbots magnetize through a script.
        // Cards wave 6 adds three: TTN_087 Absorbent Parasite (also to Beasts), DEEP_015 (also to Undead), TTN_923.
        Check(magnetic.Length == 27, "27 MagneticTask cards (12 Boomsday, TTN_700, five reprints, five of cards wave 4, Lab Constructor's Forged form TTN_730t of cards wave 5, three of cards wave 6): " + magnetic.Length + " " + string.Join(",", magnetic));
        foreach (var (reprint, original) in Pairs) Pair(reprint, original);
        foreach (string id in magnetic) Sweep(id);
        Console.WriteLine($"PASS cards wave 1 magnetic: {Pairs.Length} reprints magnetize as their originals; {magnetic.Length} MagneticTask cards magnetize");
    }

    // What the Mech is after a Magnetic minion is played on its left, then what its Deathrattle leaves.
    private sealed record Outcome(string Enchantments, int Attack, int Health, string Keywords, string Board, string Setaside, string AfterDeath);

    private static Outcome Magnetize(string id, bool roundTrip)
    {
        var g = New(CardClass.MAGE); var p = g.Player1;
        var mech = Summon(p, SpiderTank);
        var held = SabberStoneCore.Actions.Generic.DrawCard(p, Cards.FromId(id));
        p.BaseMana = 10; p.UsedMana = 0;
        var left = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id
            && t is PlayCardTask play && play.ZonePosition == 0);
        Check(left != null, id + ": a play on the left of the Mech");
        Check(g.Process(left), id + ": played on the left of the Mech");
        string keywords = string.Join(",", new (string, bool)[]
        {
            ("Taunt", mech.HasTaunt), ("Divine Shield", mech.HasDivineShield), ("Rush", mech.IsRush), ("Lifesteal", mech.HasLifeSteal),
            ("Windfury", mech.HasWindfury), ("Poisonous", mech.Poisonous), ("Stealth", mech.HasStealth), ("Charge", mech.HasCharge),
            ("Elusive", mech.CantBeTargetedBySpells), ("Deathrattle", mech.HasDeathrattle),
        }.Where(k => k.Item2).Select(k => k.Item1));
        string enchantments = string.Join(",", mech.AppliedEnchantments?.Select(e => e.Card.Id) ?? Enumerable.Empty<string>());
        string board = string.Join(",", p.BoardZone.Select(m => m.Card.Id == id ? "<magnet>" : m.Card.Id));
        string setaside = held.Zone == p.SetasideZone ? "setaside" : held.Zone?.Type.ToString() ?? "none";
        string afterDeath = null;
        void Die(SabberStoneCore.Model.Game game)
        {
            Core2026Proof.Kill(game, At<Minion>(game, mech));
            afterDeath ??= string.Join(",", game.Player1.BoardZone.Select(m => m.Card.Id + " " + m.AttackDamage + "/" + m.Health));
        }
        int attack = mech.AttackDamage, health = mech.Health;
        if (roundTrip) RoundTrip(g, id + " magnetized", Die); else Die(g);
        return new Outcome(enchantments, attack, health, keywords, board, setaside, afterDeath);
    }

    private static void Pair(string reprintId, string originalId)
    {
        Card reprint = Cards.FromId(reprintId), original = Cards.FromId(originalId);
        string row = originalId + "e";
        Check(Cards.FromAssetId(reprint[MagneticEnchantment])?.Id == row, reprintId + "'s tag 2787 names " + row);
        Outcome expected = Magnetize(originalId, roundTrip: false), actual;
        try { actual = Magnetize(reprintId, roundTrip: true); }
        catch (Exception error) { throw new Exception(reprintId + " magnetize: " + error.GetBaseException().Message); }
        Check(expected.Enchantments == row && actual.Enchantments == row, reprintId + ": the Mech carries " + row + " (" + actual.Enchantments + ")");
        Check(expected.Attack == 3 + original.ATK && expected.Health == 4 + original.Health, originalId + ": the Mech gets its stats");
        // A reprint brings the numbers of its own row (CORE_BOT_563 is printed 6/5, BOT_563 5/5), with its original's enchantment.
        Check(actual.Attack == 3 + reprint.ATK && actual.Health == 4 + reprint.Health,
            reprintId + ": +" + reprint.ATK + "/+" + reprint.Health + " (" + actual.Attack + "/" + actual.Health + ")");
        Check(actual.Keywords == expected.Keywords, reprintId + " keywords " + actual.Keywords + " vs " + expected.Keywords);
        Check(actual.Board == SpiderTank && expected.Board == SpiderTank && actual.Setaside == "setaside" && expected.Setaside == "setaside",
            reprintId + ": the magnet leaves the board (" + actual.Board + ", " + actual.Setaside + ")");
        Check(actual.AfterDeath == expected.AfterDeath, reprintId + " Deathrattle " + actual.AfterDeath + " vs " + expected.AfterDeath);
        Console.WriteLine($"  {reprintId} as {originalId}: {actual.Enchantments}, the Mech {actual.Attack}/{actual.Health} ({expected.Attack}/{expected.Health}) "
            + $"[{actual.Keywords}], after its death [{actual.AfterDeath}]");
        // Played with no Mech, it stays a minion of its own.
        var g = New(CardClass.MAGE);
        var alone = (Minion)Play(g, g.Player1, reprintId);
        Check(g.Player1.BoardZone.Single() == alone && alone.AttackDamage == reprint.ATK && alone.Health == reprint.Health,
            reprintId + " alone: a minion on the board");
    }

    // Every MagneticTask card magnetizes onto the Mech: one enchantment, the row its tag 2787 names, else its id plus "e".
    private static void Sweep(string id)
    {
        Card card = Cards.FromId(id);
        Outcome outcome;
        try { outcome = Magnetize(id, roundTrip: false); }
        catch (Exception error) { throw new Exception(id + " magnetize: " + error.GetBaseException().Message); }
        string row = card[MagneticEnchantment] != 0 ? Cards.FromAssetId(card[MagneticEnchantment]).Id : id + "e";
        Check(outcome.Enchantments == row && outcome.Board == SpiderTank && outcome.Setaside == "setaside",
            id + ": magnetized with " + row + " (" + outcome.Enchantments + "; " + outcome.Board + ")");
    }
}
