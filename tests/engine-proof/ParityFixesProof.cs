using SabberStoneCore.Actions;
using SabberStoneCore.Config;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>
/// Regression scenarios for the cards the card play check flagged (docs/parity/wild-flagged.tsv) and the two Black Empire
/// cards a reviewer marked: each scenario failed before its fix.
/// </summary>
internal static class ParityFixesProof
{
    internal static void Run()
    {
        var failures = new List<string>();
        foreach (var (name, scenario) in new (string, Action)[] {
            ("TRL_254 Mark of the Loa: Raptor branch", MarkOfTheLoa),
            ("BT_254 Sethekk Veilweaver: spell on any minion", SethekkVeilweaver),
            ("SCH_126 Disciplinarian Gandling", DisciplinarianGandling),
            ("SCH_250 Wave of Apathy", WaveOfApathy),
            ("AV_344 Dun Baldar Bridge", DunBaldarBridge),
            ("TTN_908 / LEG_TTN_908 Crusader Aura", CrusaderAura),
            ("MAW_029 / CORE_MAW_029 Weapons Expert", WeaponsExpert),
            ("VAN_NEW1_031 Animal Companion (Classic copy)", ClassicAnimalCompanion),
            ("YOG_526 Tentacle Grip", TentacleGrip),
            ("BE_998 Seeker of Prey: mortally wounded minions", SeekerOfPrey),
            ("BE_004 Rajh: every offered minion works", RajhPool),
        })
        {
            try { scenario(); Console.WriteLine("PASS parity fix: " + name); }
            catch (Exception e) { failures.Add(name + ": " + e.Message); Console.WriteLine("FAIL parity fix: " + name + ": " + e); }
        }
        if (failures.Count != 0) throw new Exception("parity fixes failed:\n" + string.Join("\n", failures));
    }

    private static Game NewGame(int seed = 7, CardClass first = CardClass.MAGE, CardClass second = CardClass.WARRIOR,
        FormatType format = FormatType.FT_WILD)
    {
        var game = new Game(new GameConfig { RandomSeed = seed, StartPlayer = 1, Shuffle = false, SkipMulligan = true,
            Player1HeroClass = first, Player2HeroClass = second, History = true, Logging = false,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList(), FormatType = format });
        game.StartGame();
        return game;
    }

    private static void PlayOption(Game game, Controller player, IPlayable source, int option, ICharacter target = null)
    {
        player.BaseMana = 10; player.UsedMana = 0; player.TemporaryMana = 0;
        var task = player.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id
            && t.Target?.Id == target?.Id && t.ChooseOne == option);
        Core2026Proof.Check(task != null, $"legal play missing: {source.Card.Id} option {option}");
        Core2026Proof.Check(game.Process(task), $"legal play rejected: {source.Card.Id} option {option}");
    }

    private static void MarkOfTheLoa()
    {
        var game = NewGame(first: CardClass.DRUID);
        var p = game.Player1;
        var mark = Add(p, "TRL_254");
        PlayOption(game, p, mark, 2);
        var raptors = p.BoardZone.Where(m => m.Card.Id == "TRL_254t").ToArray();
        Core2026Proof.Check(raptors.Length == 2 && raptors.All(r => r.AttackDamage == 3 && r.Health == 2),
            "Raptor Pack summons two 3/2 Raptors; board: " + string.Join(",", p.BoardZone.Select(m => m.Card.Id)));
    }

    private static void SethekkVeilweaver()
    {
        var game = NewGame(first: CardClass.PRIEST);
        var p = game.Player1;
        Summon(p, "BT_254");
        var foe = Summon(game.Player2, "CS2_182");
        var mark = Add(p, "CS2_084");
        int before = p.HandZone.Count;
        PlayEntity(game, p, mark, foe);
        Core2026Proof.Check(p.HandZone.Count == before && p.HandZone.Last() is Spell s && s.Card.Class == CardClass.PRIEST,
            "a spell cast on an enemy minion adds a Priest spell");
        int count = p.HandZone.Count;
        Play(game, p, "CS2_023");
        Core2026Proof.Check(p.HandZone.Count == count + 2, "an untargeted spell adds nothing (Arcane Intellect draws two)");
    }

    private static void DisciplinarianGandling()
    {
        var game = NewGame(first: CardClass.PRIEST);
        var p = game.Player1;
        var gandling = Summon(p, "SCH_126");
        var raptor = Play(game, p, "CS2_172");
        Core2026Proof.Check(!p.BoardZone.Contains(raptor), "the played minion is destroyed");
        var student = p.BoardZone.SingleOrDefault(m => m.Card.Id == "SCH_126t");
        Core2026Proof.Check(student != null && student.AttackDamage == 4 && student.Health == 4 && p.BoardZone.Contains(gandling),
            "a 4/4 Failed Student is summoned and Gandling stays");
        var game2 = NewGame(first: CardClass.PRIEST);
        var played = Play(game2, game2.Player1, "SCH_126");
        Core2026Proof.Check(game2.Player1.BoardZone.Contains(played) && game2.Player1.BoardZone.Count == 1, "Gandling does not destroy itself");
    }

    private static void WaveOfApathy()
    {
        var game = NewGame(first: CardClass.PRIEST);
        var p = game.Player1;
        var yeti = Summon(game.Player2, "CS2_182");
        var raptor = Summon(game.Player2, "CS2_172");
        Play(game, p, "SCH_250");
        Core2026Proof.Check(yeti.AttackDamage == 1 && raptor.AttackDamage == 1, "enemy minions' Attack is 1");
        Play(game, p, "CS2_092", yeti); // Blessing of Kings: +4/+4 on top of the set Attack
        Core2026Proof.Check(yeti.AttackDamage == 5, "a later buff stacks on the set Attack: " + yeti.AttackDamage);
        End(game);
        Core2026Proof.Check(yeti.AttackDamage == 5 && raptor.AttackDamage == 1, "lasts through the opponent's turn");
        End(game);
        Core2026Proof.Check(yeti.AttackDamage == 8 && raptor.AttackDamage == 3,
            $"at the start of your next turn the Attack returns, the later buff kept: yeti {yeti.AttackDamage}, raptor {raptor.AttackDamage}");
    }

    private static void DunBaldarBridge()
    {
        var game = NewGame(first: CardClass.PALADIN);
        var p = game.Player1;
        Play(game, p, "AV_344");
        Play(game, p, "EX1_621"); // a Holy spell while the objective is up (AuraSpellRules.BeginCast)
        var raptor = (Minion)Play(game, p, "CS2_172");
        Core2026Proof.Check(raptor.AttackDamage == 5 && raptor.Health == 4, "a played minion gets +2/+2");
        p.BaseMana = 10; p.UsedMana = 0;
        var power = p.Hero.HeroPower;
        Core2026Proof.Check(game.Process(HeroPowerTask.Any(p)), "Hero Power used");
        var recruit = p.BoardZone.Last();
        Core2026Proof.Check(recruit != raptor && recruit.AttackDamage == recruit.Card.ATK + 2 && recruit.Health == recruit.Card.Health + 2,
            "the minion the Hero Power summons gets +2/+2");
        Core2026Proof.Check(power.AppliedEnchantments == null || power.AppliedEnchantments.All(e => e.Card.Id != "AV_344e"), "the Hero Power is not buffed");
    }

    private static void CrusaderAura()
    {
        foreach (var id in new[] { "TTN_908", "LEG_TTN_908" })
        {
            var game = NewGame(first: CardClass.PALADIN);
            var p = game.Player1;
            Play(game, p, id);
            Play(game, p, "EX1_621"); // a Holy spell while the objective is up (AuraSpellRules.BeginCast)
            var raptor = Summon(p, "CS2_172");
            Attack(game, raptor, game.Player2.Hero);
            Core2026Proof.Check(raptor.AttackDamage == 5 && raptor.Health == 3, $"{id}: the attacking minion gets +2/+1");
            Core2026Proof.Check(game.Player2.Hero.Health == 25, $"{id}: the buff lands before the damage ({game.Player2.Hero.Health})");
        }
    }

    private static void WeaponsExpert()
    {
        foreach (var id in new[] { "MAW_029", "CORE_MAW_029" })
        {
            var game = NewGame(first: CardClass.WARRIOR, second: CardClass.MAGE);
            var p = game.Player1;
            Play(game, p, "CS2_106");
            var axe = p.Hero.Weapon;
            Play(game, p, id);
            Core2026Proof.Check(axe.AttackDamage == 4 && axe.Durability == 3, $"{id}: the weapon gets +1 Attack and +1 Durability ({axe.AttackDamage}/{axe.Durability})");
        }
    }

    private static void ClassicAnimalCompanion()
    {
        foreach (var format in new[] { FormatType.FT_WILD, FormatType.FT_STANDARD })
        {
            var game = NewGame(first: CardClass.HUNTER, format: format);
            var p = game.Player1;
            Play(game, p, "VAN_NEW1_031");
            Core2026Proof.Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.IsRace(Race.BEAST), $"{format}: a Beast companion is summoned");
        }
    }

    private static void TentacleGrip()
    {
        var game = NewGame(first: CardClass.ROGUE);
        var p = game.Player1;
        var yeti = Summon(game.Player2, "CS2_182");
        Play(game, p, "YOG_526", game.Player2.Hero);
        Core2026Proof.Check(game.Player2.Hero.Health == 27, "3 damage to the target hero: " + game.Player2.Hero.Health);
        int hand = p.HandZone.Count;
        Play(game, p, "YOG_526", yeti);
        Core2026Proof.Check(yeti.Damage == 3, "3 damage to the target minion: " + yeti.Damage);
        Core2026Proof.Check(p.HandZone.Count == hand + 1 && p.HandZone.Last().Card.Id == "YOG_514", "Combo: a Chaotic Tendril");
    }

    private static void SeekerOfPrey()
    {
        // Advanced rulebook: an area effect deals all its damage, then the "after this takes damage" events resolve, and a
        // destroying trigger ignores mortally wounded characters. So Seeker destroys the enemy the spell does not kill.
        for (int seed = 1; seed <= 12; seed++)
            foreach (bool ownSpell in new[] { true, false })
            {
                var game = NewGame(seed, CardClass.ROGUE, CardClass.WARLOCK);
                var p = game.Player1;
                var seeker = Summon(p, "BE_998");
                var dying = Summon(game.Player2, "CS2_172");
                var survivor = Summon(game.Player2, "CS2_182");
                if (!ownSpell) End(game);
                var caster = ownSpell ? p : game.Player2;
                Play(game, caster, "CS2_062"); // Hellfire: 3 damage to all characters
                Core2026Proof.Check(!game.Player2.BoardZone.Contains(dying) && !game.Player2.BoardZone.Contains(survivor),
                    $"seed {seed} ({(ownSpell ? "Seeker's owner" : "the opponent")} casts): Seeker destroys the minion the spell does not kill");
            }
    }

    private static void RajhPool()
    {
        var game = NewGame(first: CardClass.PALADIN);
        var pool = AssembleRules.Candidates(game, game.Player1, "BE_004", 132353);
        Core2026Proof.Check(pool.Length >= 7, "Rajh pool");
        // A reference trigger (end of your turn) and a reference payload (4 damage to the enemy hero) from CATA_999.
        var reference = Cards.FromId("CATA_999");
        foreach (var card in pool)
        {
            Core2026Proof.Check(card.Power?.Trigger != null && card.Power.PowerTask == null && card.Power.DeathrattleTask == null,
                card.Id + ": a continuous trigger");
            if (card.Id != reference.Id)
            {
                // The card's payload on an end-of-turn passive, and its trigger with the reference payload.
                Passive(card.Id + " payload", reference, card, g => true);
                Passive(card.Id + " trigger", card, reference, g => g.Player2.Hero.Health <= 21);
            }
        }
        Console.WriteLine("Rajh offered minions: " + string.Join(",", pool.Select(c => c.Id)));
    }

    private static void Passive(string label, Card top, Card bottom, Func<Game, bool> fired)
    {
        // The same turn with and without the passive: a spell, a minion, the end of the turn.
        string Turn(bool install, out Game played)
        {
            var game = NewGame(first: CardClass.PALADIN);
            var p = game.Player1;
            var rajh = Summon(p, "CS2_182");
            if (install) BasicHeroPowerRules.InstallPassive(p, rajh, Card.CreateAssembledCard(top, top, bottom));
            Summon(p, "CS2_172");
            Summon(game.Player2, "CS2_182");
            p.Hero.Damage = 5;
            game.Player2.Hero.Damage = 5;
            Play(game, p, "CS2_023");
            Play(game, p, "CS2_172");
            End(game);
            played = game;
            return Digest(game);
        }
        string control = Turn(false, out _), result = Turn(true, out var withPassive);
        Core2026Proof.Check(result != control && fired(withPassive), label + ": the passive did something by the end of the turn");
        End(withPassive);
        End(withPassive);
    }

    private static string Digest(Game game) => string.Join("|", new[] { game.Player1, game.Player2 }.Select(c =>
        $"{c.Hero.Health}/{c.Hero.Armor}/{c.Hero.HasDivineShield}/{c.HandZone.Count}/{c.DeckZone.Count}/" +
        string.Join(",", c.HandZone.Select(h => h.Card.Id + ":" + (h is Minion hm ? hm.AttackDamage + "/" + hm.Health : ""))) + "/" +
        string.Join(",", c.BoardZone.Select(m => m.Card.Id + ":" + m.AttackDamage + "/" + m.Health))));
}
