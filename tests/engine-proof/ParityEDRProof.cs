using HsSim;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>Into the Emerald Dream (set 1946, EDR_ and the FIR_ mini-set) parity scenarios against the retail 37.2.2 text.
/// Each scenario runs the card through the real play path and checks the printed effect. The per-card proofs under
/// Sets/EMERALD_DREAM stay the detailed record; these are independent checks of the printed text.</summary>
internal static class ParityEDRProof
{
    private static readonly List<string> Failures = new();
    private static int passed;
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, "ParityEDR: " + message);

    internal static void Run()
    {
        Failures.Clear(); passed = 0;
        foreach (var (name, scenario) in Scenarios())
        {
            try { scenario(); passed++; }
            catch (Exception e) { Failures.Add(name + ": " + e.Message); }
        }
        foreach (var failure in Failures) Console.WriteLine("FAIL ParityEDR " + failure);
        if (Failures.Count > 0) throw new Exception($"ParityEDR: {Failures.Count} scenario(s) failed");
        Console.WriteLine($"PASS ParityEDR: {passed} scenarios");
    }

    private static Game New(CardClass cls = CardClass.MAGE) => HeraldProof.New(cls);

    private static void Free(Game g, Controller p, IPlayable source, ICharacter target = null, int mana = 10)
    {
        p.BaseMana = mana; p.UsedMana = 0; p.TemporaryMana = 0;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "play accepted: " + source.Card.Id);
    }

    private static IPlayable Cast(Game g, Controller p, string id, ICharacter target = null)
    {
        var card = Add(p, id); Free(g, p, card, target); return card;
    }

    private static void HeroAttack(Game g, Controller p, ICharacter target)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);
        Check(task != null && g.Process(task), "hero attack accepted");
    }

    private static void UsePower(Game g, Controller p) => EmeraldDreamBatch3Proof.UsePower(g, p);

    private static IEnumerable<(string, Action)> Scenarios()
    {
        yield return ("EDR_421 Omen Deathrattle 1 plus 1 per attack", Omen);
        yield return ("EDR_014 Verdant Dreamsaber attacks two minions only at Cost 3 or less", VerdantDreamsaber);
        yield return ("EDR_453 Briarspawn Drake excess hits the hero", BriarspawnDrake);
        yield return ("EDR_480 Goldrinn doubles Beast damage only", Goldrinn);
        yield return ("EDR_258 Toreth Divine Shields take three hits", Toreth);
        yield return ("EDR_471 Tortolla gains Armor and Attack", Tortolla);
        yield return ("EDR_255 Renewing Flames reselects the lowest Health enemy", RenewingFlames);
        yield return ("EDR_842 Defiled Spear hits another enemy", DefiledSpear);
        yield return ("EDR_844 Naralex first Dragon each turn costs 1", Naralex);
        yield return ("EDR_489 Agamaggan next card costs the opponent's Health", Agamaggan);
        yield return ("EDR_484 Scavenging Flytrap gains a dead minion's Attack", Flytrap);
        yield return ("EDR_232 Typhoon shuffles every minion into a deck", Typhoon);
        yield return ("EDR_483 Fractured Power destroys one and gains two later", FracturedPower);
        yield return ("EDR_482 Rotten Apple heals 12 then burns twice", RottenApple);
        yield return ("EDR_861 Tranquil Treant gives both players a crystal", TranquilTreant);
        yield return ("EDR_819 Ursoc attacks all and resurrects its kills", Ursoc);
        yield return ("EDR_818 Nythendra splits and reforms", Nythendra);
        yield return ("EDR_465 Ysondre summons one Dragon per death", Ysondre);
        yield return ("EDR_481 Mythical Runebear copies itself at 4 Attack", Runebear);
        yield return ("EDR_469 Slumbering Sprite wakes on Hero Power", SlumberingSprite);
        yield return ("EDR_470 Barkshield Sentinel gains Health on Hero Power", Barkshield);
        yield return ("EDR_477 Glowroot Lure costs less per Hero Power", GlowrootLure);
        yield return ("EDR_978 Meadowstrider returns to the deck bottom at 1", Meadowstrider);
        yield return ("EDR_238 Merithra resurrects different 8+ Cost minions", Merithra);
        yield return ("EDR_892 Ferocious Felbat resurrects and copies", Felbat);
        yield return ("EDR_252 Mark of Ursol sets 1/1 or 3/3", MarkOfUrsol);
        yield return ("EDR_262 Spirit Bond summons a Wolf on a kill", SpiritBond);
        yield return ("EDR_459 Afflicted Devastator both halves", AfflictedDevastator);
        yield return ("EDR_531 Siphoning Growth destroys for 8 Armor", SiphoningGrowth);
        yield return ("EDR_804 Divination needs a friendly Wisp", Divination);
        yield return ("EDR_971 EDR_942 EDR_816 end of turn bodies", EndOfTurnBodies);
        yield return ("EDR_468 Eggbasher damages and buffs", Eggbasher);
        yield return ("EDR_890 Nightmare Dragonkin discounts the right-most card", NightmareDragonkin);
        yield return ("EDR_495 Twisted Treant debuffs both hands", TwistedTreant);
        yield return ("FIR_940 Zaqali Flamemancer needs distinct Costs", Zaqali);
        yield return ("FIR_953 Magma Hound splits its Attack after surviving", MagmaHound);
        yield return ("FIR_955 Emberroot Destroyer only on your turn", Emberroot);
        yield return ("FIR_958 Tindral Sageswift 1 or 4 by turn", Tindral);
        yield return ("FIR_919 Everburning Phoenix discount and return", Phoenix);
        yield return ("FIR_928 Keeper of Flame buffs the hand", KeeperOfFlame);
        yield return ("FIR_954 Conflagrate owner draws", Conflagrate);
        yield return ("EDR_523 EDR_781 Web of Deception bounces Harbinger", WebHarbinger);
        yield return ("EDR_540 Twisted Webweaver draws on a repeated minion", Webweaver);
        yield return ("EDR_271 Grove Shaper summons a Treant after a Nature spell", GroveShaper);
        yield return ("FIR_910 Scorching Winds discards a Fire spell for 3 more", ScorchingWinds);
        yield return ("FIR_923 Flames of the Firelord 4 or 8", FlamesOfTheFirelord);
        yield return ("FIR_941 Searing Reflection summons an 8/8 Divine Shield copy", SearingReflection);
        yield return ("FIR_902 Sigil of Cinder fires 6 at the next turn start", SigilOfCinder);
        yield return ("EDR_457 Brood Keeper equips with a Dragon in hand", BroodKeeper);
        yield return ("FIR_961 Ashleaf Pixie with a 5+ Cost spell", AshleafPixie);
        yield return ("EDR_254 Animated Moonwell gains the spell's Cost", AnimatedMoonwell);
        yield return ("EDR_853 Broll summons an Animal Companion", Broll);
        yield return ("EDR_492 Mother Duck summons three Rush Ducklings", MotherDuck);
        yield return ("EDR_464 Tyrande casts the next 3 spells twice", Tyrande);
        yield return ("EDR_031 Ohn'ahra plays the top 3 deck cards", Ohnahra);
        yield return ("EDR_001 Hopeful Dryad gets a Dream card", HopefulDryad);
        yield return ("EDR_491 Archdruid of Thorns gains this turn's Deathrattles", ArchdruidOfThorns);
        yield return ("FIR_927 Emberscarred Whelp discovers a 5-Cost card and a crystal next turn", EmberscarredWhelp);
        yield return ("EDR_472 Weaver of the Cycle needs a 5+ Cost spell", WeaverOfTheCycle);
    }

    private static void Omen()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var omen = (Minion)Cast(g, p, "EDR_421");
        var a = Summon(p.Opponent, "CS2_182"); var b = Summon(p.Opponent, "CS2_182");
        Attack(g, omen, a);
        Check(omen.NumAttacksThisTurn == 1 && !omen.IsExhausted, "Windfury leaves a second attack");
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == omen.Id && t.Target?.Id == b.Id);
        Check(task != null && g.Process(task), "second attack the same turn");
        var survivor = Summon(p.Opponent, "CS2_182");
        Kill(g, omen);
        Check(survivor.Damage == 3 && p.Opponent.Hero.Damage == 3, "Deathrattle deals 1 + 2 attacks = 3: " + survivor.Damage);
    }

    private static void VerdantDreamsaber()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var w1 = Summon(p.Opponent, "CS2_231"); var w2 = Summon(p.Opponent, "CS2_231"); var y = Summon(p.Opponent, "CS2_182");
        var full = (Minion)Cast(g, p, "EDR_014");
        Check(full.Damage == 0 && y.Damage == 0 && !w1.IsDead, "at Cost 5 nothing attacks");
        var cheap = Add(p, "EDR_014"); cheap.Cost = 3;
        Free(g, p, cheap);
        var hit = new[] { w1, w2, y }.Count(m => m.IsDead || m.Damage > 0 || m.Zone != p.Opponent.BoardZone);
        Check(hit == 2, "exactly two different enemy minions were attacked: " + hit);
        Check(((Minion)cheap).Damage == new[] { w1, w2, y }.Where(m => m.IsDead || m.Damage > 0 || m.Zone != p.Opponent.BoardZone).Sum(m => m.Card.ATK), "took both defenders' Attack");
    }

    private static void BriarspawnDrake()
    {
        var g = New(); var p = g.Player1;
        var drake = Summon(p, "EDR_453"); Summon(p.Opponent, "CS2_231");
        End(g);
        Check(p.Opponent.BoardZone.Count == 0 && p.Opponent.Hero.Health == 30 - 11, "12 Attack into a 1/1: 11 excess to the hero: " + p.Opponent.Hero.Health);
        Check(drake.Damage == 1, "took the Wisp's Attack");
        End(g); End(g);
        Check(p.Opponent.Hero.Health == 19, "no enemy minion: no attack and no face hit");
    }

    private static void Goldrinn()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Summon(p, "EDR_480");
        var croc = Summon(p, "CS2_120"); var yeti = Summon(p, "CS2_182");
        Attack(g, croc, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 4, "Beast deals double: " + p.Opponent.Hero.Damage);
        Attack(g, yeti, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 8, "non-Beast deals normal damage");
    }

    private static void Toreth()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var toreth = Summon(p, "EDR_258"); var squire = Summon(p, "EX1_008");
        Check(toreth.HasDivineShield && toreth.HasTaunt, "Toreth has Divine Shield and Taunt");
        Cast(g, p, "CS2_008", squire); Cast(g, p, "CS2_008", squire);
        Check(squire.HasDivineShield && squire.Damage == 0, "two hits leave the shield");
        Cast(g, p, "CS2_008", squire);
        Check(!squire.HasDivineShield && squire.Damage == 0 && !squire.IsDead, "third hit breaks it");
        Cast(g, p, "CS2_008", squire);
        Check(squire.IsDead || squire.Zone != p.BoardZone, "then damage lands");
    }

    private static void Tortolla()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var t = Summon(p, "EDR_471");
        Check(t.HasTaunt && t.CantBeTargetedBySpells, "Taunt and Elusive");
        var y = Summon(p.Opponent, "CS2_182");
        End(g);
        Attack(g, y, t);
        Check(p.Hero.Armor == 1 && t.AttackDamage == 2, "after damage: +1 Armor, +1 Attack");
    }

    private static void RenewingFlames()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        p.Hero.Damage = 20;
        var wisp = Summon(p.Opponent, "CS2_231"); var yeti = Summon(p.Opponent, "CS2_182");
        Cast(g, p, "EDR_255");
        Check(wisp.IsDead || wisp.Zone != p.Opponent.BoardZone, "first hit takes the 1-Health Wisp");
        Check(yeti.IsDead || yeti.Zone != p.Opponent.BoardZone, "second hit takes the next-lowest, the Yeti");
        Check(p.Opponent.Hero.Damage == 0, "hero untouched");
        Check(p.Hero.Damage == 10, "Lifesteal heals the full 10: " + p.Hero.Damage);
    }

    private static void DefiledSpear()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Cast(g, p, "EDR_842");
        var yeti = Summon(p.Opponent, "CS2_182");
        HeroAttack(g, p, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 2 && yeti.Damage == 2, "the other enemy takes the hero's Attack: " + yeti.Damage);
    }

    private static void Naralex()
    {
        var g = New(); var p = g.Player1;
        Summon(p, "EDR_844");
        var d1 = Add(p, "EDR_453"); var d2 = Add(p, "EDR_453"); var y = Add(p, "CS2_182"); g.AuraUpdate();
        Check(d1.Cost == 1 && d2.Cost == 1 && y.Cost == 4, "Dragons cost 1, others unchanged: " + d1.Cost + " " + d2.Cost + " " + y.Cost + " dragon " + d1.Card.IsRace(Race.DRAGON));
        Free(g, p, d1);
        Check(p.UsedMana == 1 && d2.Cost == 10, "after the first Dragon the next costs full: " + d2.Cost);
        End(g); End(g); g.AuraUpdate();
        Check(d2.Cost == 1, "next turn the first Dragon costs 1 again");
    }

    private static void Agamaggan()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Cast(g, p, "EDR_489");
        p.Opponent.Hero.Armor = 5;
        var yeti = Add(p, "CS2_182");
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == yeti.Id);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0, "no Mana spent: " + p.UsedMana);
        Check(p.Opponent.Hero.Health == 26 && p.Opponent.Hero.Armor == 5, "opponent loses 4 Health, Armor ignored: " + p.Opponent.Hero.Health + "/" + p.Opponent.Hero.Armor);
        var next = Add(p, "CS2_182"); Free(g, p, next);
        Check(p.UsedMana == 4 && p.Opponent.Hero.Health == 26, "only the next card");
    }

    private static void Flytrap()
    {
        var g = New(); var p = g.Player1;
        var trap = Summon(p, "EDR_484"); var y = Summon(p.Opponent, "CS2_182"); var w = Summon(p, "CS2_120");
        Kill(g, y); Kill(g, w);
        Check(trap.AttackDamage == 2 + 4 + 2, "gains the Attack of both deaths: " + trap.AttackDamage);
    }

    private static void Typhoon()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Summon(p, "CS2_182"); Summon(p, "CS2_231"); Summon(p.Opponent, "CS2_120");
        int decks = p.DeckZone.Count + p.Opponent.DeckZone.Count;
        Cast(g, p, "EDR_232");
        Check(p.BoardZone.Count == 0 && p.Opponent.BoardZone.Count == 0, "boards empty");
        Check(p.DeckZone.Count + p.Opponent.DeckZone.Count == decks + 3, "three minions in the decks");
    }

    private static void FracturedPower()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var spell = Add(p, "EDR_483"); Free(g, p, spell, mana: 5);
        Check(p.BaseMana == 4, "one crystal destroyed: " + p.BaseMana);
        End(g); End(g);
        Check(p.BaseMana == 5, "next own turn: normal +1 only: " + p.BaseMana);
        End(g); End(g);
        Check(p.BaseMana == 8 && p.RemainingMana == 8, "second own turn: +1 and two full crystals: " + p.BaseMana);
        End(g); End(g);
        Check(p.BaseMana == 9, "only once");
    }

    private static void RottenApple()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        p.Hero.Damage = 20;
        Cast(g, p, "EDR_482");
        Check(p.Hero.Damage == 8, "restores 12");
        End(g);
        Check(p.Hero.Damage == 11, "3 at the end of this turn: " + p.Hero.Damage);
        End(g); End(g);
        Check(p.Hero.Damage == 14, "3 at the end of the next turn");
        End(g); End(g);
        Check(p.Hero.Damage == 14, "then stops");
    }

    private static void TranquilTreant()
    {
        var g = New(); var p = g.Player1;
        p.BaseMana = 5; p.Opponent.BaseMana = 5;
        var t = Summon(p, "EDR_861"); p.UsedMana = 0;
        Kill(g, t);
        Check(p.BaseMana == 6 && p.Opponent.BaseMana == 6, "both gain a crystal");
        Check(p.RemainingMana == 5, "empty for the owner");
    }

    private static void Ursoc()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Summon(p.Opponent, "CS2_231"); Summon(p.Opponent, "CS2_231"); Summon(p, "CS2_231");
        var ursoc = (Minion)Cast(g, p, "EDR_819");
        Check(p.BoardZone.Count == 1 && p.Opponent.BoardZone.Count == 0, "attacked all other minions");
        Check(ursoc.Damage == 3, "took three hits");
        Kill(g, ursoc);
        Check(p.BoardZone.Count == 3 && p.BoardZone.All(m => m.Card.Id == "CS2_231") && p.Opponent.BoardZone.Count == 0,
            "resurrects all three for its owner: " + p.BoardZone.Count);
    }

    private static void Nythendra()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var n = Summon(p, "EDR_818");
        Check(n.HasTaunt, "Taunt");
        Kill(g, n);
        var beetles = p.BoardZone.Where(m => m.Card.Id == "EDR_818t").ToArray();
        Check(beetles.Length == 7 && beetles.All(b => b.AttackDamage == 1 && b.Health == 1), "seven 1/1 Beetles: " + beetles.Length);
        End(g);
        Kill(g, beetles[0]);
        End(g);
        var re = p.BoardZone.Single();
        Check(re.Card.Id == "EDR_818" && re.AttackDamage == 6 && re.Health == 6, "reforms 6/6 from six Beetles");
    }

    private static void Ysondre()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var y = Summon(p, "EDR_465"); Kill(g, y);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.IsRace(Race.DRAGON), "first death: one Dragon");
        StandardSetsProof.ParkBoard(p);
        y = Summon(p, "EDR_465"); Kill(g, y);
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.Card.IsRace(Race.DRAGON)), "second death: two Dragons: " + p.BoardZone.Count);
    }

    private static void Runebear()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Cast(g, p, "EDR_481");
        Check(p.BoardZone.Count == 1, "3 Attack: no copy");
        var bear = Add(p, "EDR_481");
        Generic.AddEnchantmentBlock(g, Cards.FromId("EDR_471e"), p.Hero, bear);
        Free(g, p, bear);
        Check(p.BoardZone.Count == 3 && p.BoardZone.Count(m => m.AttackDamage == 4) == 2, "4 Attack: summons a copy of this");
    }

    private static void SlumberingSprite()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var s = (Minion)Cast(g, p, "EDR_469");
        Check(s.IsDormant, "starts Dormant");
        UsePower(g, p);
        Check(!s.IsDormant, "awakens after the Hero Power");
    }

    private static void Barkshield()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var s = Summon(p, "EDR_470");
        UsePower(g, p);
        Check(s.Health == 4 && s.HasTaunt, "+2 Health");
    }

    private static void GlowrootLure()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var lure = Add(p, "EDR_477");
        Check(lure.Cost == 6, "base 6");
        UsePower(g, p); End(g); End(g); UsePower(g, p);
        Check(lure.Cost == 4, "two uses: 4: " + lure.Cost);
    }

    private static void Meadowstrider()
    {
        var g = New(); var p = g.Player1;
        var m = Summon(p, "EDR_978");
        Kill(g, m);
        var bottom = p.DeckZone[0];
        Check(bottom.Card.Id == "EDR_978" && bottom.Cost == 1, "a 1-Cost Meadowstrider on the bottom");
    }

    private static void Merithra()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Kill(g, Summon(p, "EDR_480")); Kill(g, Summon(p, "EDR_480")); Kill(g, Summon(p, "EDR_453")); Kill(g, Summon(p, "CS2_182"));
        Cast(g, p, "EDR_238");
        var ids = p.BoardZone.Select(m => m.Card.Id).OrderBy(x => x).ToArray();
        Check(ids.SequenceEqual(new[] { "EDR_238", "EDR_453", "EDR_480" }), "one of each different 8+ Cost minion: " + string.Join(",", ids));
    }

    private static void Felbat()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Kill(g, Summon(p, "EDR_978"));
        var bat = Summon(p, "EDR_892"); Kill(g, bat);
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.Card.Id == "EDR_978"), "resurrected plus a copy");
        StandardSetsProof.ParkBoard(p);
        var bat2 = Summon(p, "EDR_892"); Kill(g, bat2);
        Check(p.BoardZone.All(m => m.Card.Id != "EDR_892"), "never resurrects a Felbat");
    }

    private static void MarkOfUrsol()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var enemy = Summon(p.Opponent, "CS2_182"); var mine = Summon(p, "CS2_231");
        Cast(g, p, "EDR_252", enemy);
        Check(enemy.AttackDamage == 1 && enemy.Health == 1, "enemy 1/1");
        Cast(g, p, "EDR_252", mine);
        Check(mine.AttackDamage == 3 && mine.Health == 3, "friendly 3/3");
    }

    private static void SpiritBond()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var wisp = Summon(p.Opponent, "CS2_231"); var yeti = Summon(p.Opponent, "CS2_182");
        Cast(g, p, "EDR_262", yeti);
        Check(p.BoardZone.Count == 0 && yeti.Damage == 3, "survivor: no Wolf");
        Cast(g, p, "EDR_262", wisp);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].AttackDamage == 3 && p.BoardZone[0].Health == 2 && p.BoardZone[0][GameTag.RUSH] == 1, "kill: 3/2 Rush Wolf");
    }

    private static void AfflictedDevastator()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var mine = Summon(p, "CS2_182"); var enemy = Summon(p.Opponent, "CS2_182");
        var dev = (Minion)Cast(g, p, "EDR_459");
        Check(mine.Damage == 3 && dev.Damage == 0 && enemy.Damage == 0 && p.Hero.Damage == 0, "3 to other friendly minions only");
        Kill(g, dev);
        Check(enemy.Damage == 3 && p.Opponent.Hero.Damage == 0 && mine.Damage == 3, "Deathrattle: 3 to enemy minions only");
    }

    private static void SiphoningGrowth()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var y = Summon(p, "CS2_182");
        Cast(g, p, "EDR_531", y);
        Check(y.IsDead || y.Zone != p.BoardZone, "destroyed");
        Check(p.Hero.Armor == 8, "8 Armor");
    }

    private static void Divination()
    {
        var g = New(); var p = g.Player1;
        var yeti = Summon(p, "CS2_182"); var wisp = Summon(p, "CS2_231");
        var spell = Add(p, "EDR_804");
        p.BaseMana = 10; p.UsedMana = 0;
        Check(!p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == spell.Id && t.Target?.Id == yeti.Id), "a non-Wisp is not a target");
        int hand = p.HandZone.Count;
        Free(g, p, spell, wisp);
        Check(wisp.Zone != p.BoardZone && p.HandZone.Count == hand - 1 + 3, "Wisp destroyed, three drawn");
    }

    private static void EndOfTurnBodies()
    {
        var g = New(); var p = g.Player1;
        p.Hero.Damage = 10; p.Opponent.Hero.Damage = 10;
        Summon(p, "EDR_971"); Summon(p, "EDR_942"); var mosquito = Summon(p, "EDR_816"); var yeti = Summon(p, "CS2_182");
        End(g);
        Check(p.Hero.Damage == 7 && p.Opponent.Hero.Damage == 7, "Critter Caretaker heals both heroes 3");
        Check(p.Hero.HasDivineShield, "Curious Cumulus gives the hero Divine Shield");
        Check(yeti.AttackDamage == 5 && mosquito.AttackDamage == 1, "Mosquito: +1 Attack to others only");
    }

    private static void Eggbasher()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var y = Summon(p, "CS2_182");
        Cast(g, p, "EDR_468", y);
        Check(y.Damage == 1 && y.AttackDamage == 8, "1 damage and +4 Attack");
    }

    private static void NightmareDragonkin()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var left = Add(p, "CS2_182"); var right = Add(p, "CS2_182");
        var d = Summon(p, "EDR_890"); Kill(g, d);
        Check(right.Cost == 2 && left.Cost == 4, "right-most card -2");
    }

    private static void TwistedTreant()
    {
        var g = New(); var p = g.Player1;
        var mine = Add(p, "CS2_182"); var theirs = Add(p.Opponent, "CS2_182");
        var t = Summon(p, "EDR_495"); Kill(g, t);
        Check(((Minion)mine).AttackDamage == 2 && ((Minion)theirs).AttackDamage == 2, "-2 Attack in each hand");
    }

    private static void Zaqali()
    {
        var g = New(); var p = g.Player1;
        var a = Add(p, "CS2_182"); var b = Add(p, "CS2_231");
        Cast(g, p, "FIR_940");
        Check(a.Cost == 2 && b.Cost == 0, "distinct: -2");
        var g2 = New(); var q = g2.Player1;
        var c1 = Add(q, "CS2_182"); var c2 = Add(q, "CS2_182");
        Cast(g2, q, "FIR_940");
        Check(c1.Cost == 4 && c2.Cost == 4, "a repeated Cost: nothing");
    }

    private static void MagmaHound()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var hound = (Minion)Cast(g, p, "FIR_953");
        var yeti = Summon(p.Opponent, "CS2_182");
        Attack(g, hound, yeti);
        Check(hound.Damage == 4, "survived");
        Check(p.Opponent.Hero.Damage + (yeti.Damage - 5) == 5 || p.Opponent.Hero.Damage + yeti.Damage - 5 == 5, "5 split among the enemies: hero " + p.Opponent.Hero.Damage + " yeti " + yeti.Damage);
        Check(yeti.Damage <= 5 + 5, "bounded");
        var g2 = New(CardClass.HUNTER); var q = g2.Player1;
        var h2 = Summon(q, "FIR_953");
        End(g2); End(g2);
        Attack(g2, h2, q.Opponent.Hero);
        Check(q.Opponent.Hero.Damage == 5, "hero attack: no split");
    }

    private static void Emberroot()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Summon(p, "FIR_955"); var yeti = Summon(p.Opponent, "CS2_182");
        Cast(g, p, "CS2_008", p.Hero);
        Check(yeti.Damage == 3, "own turn: 3 to an enemy minion");
        End(g);
        var o = p.Opponent; o.BaseMana = 10; o.UsedMana = 0;
        var moon = Add(o, "CS2_008"); Free(g, o, moon, p.Hero);
        Check(yeti.Damage == 3, "opponent's turn: nothing");
    }

    private static void Tindral()
    {
        var g = New(); var p = g.Player1;
        var yeti = Summon(p.Opponent, "CS2_182");
        Kill(g, Summon(p, "FIR_958"));
        Check(yeti.Damage == 1 && p.Opponent.Hero.Damage == 1, "own turn: 1");
        End(g);
        Kill(g, Summon(p, "FIR_958"));
        Check(yeti.IsDead || yeti.Damage == 5, "opponent's turn: 4");
        Check(p.Opponent.Hero.Damage == 5, "hero 1 + 4");
    }

    private static void Phoenix()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var ph = Add(p, "FIR_919");
        Check(ph.Cost == 4, "base 4");
        Cast(g, p, "CS2_231"); Cast(g, p, "CS2_231");
        Check(ph.Cost == 2, "two cards played: 2");
        Free(g, p, ph);
        Kill(g, (Minion)ph);
        Check(!p.HandZone.Any(c => c.Card.Id == "FIR_919"), "not yet");
        End(g);
        Check(p.HandZone.Count(c => c.Card.Id == "FIR_919") == 1, "another Phoenix at end of turn");
        End(g);
        Check(p.HandZone.Count(c => c.Card.Id == "FIR_919") == 1, "only once");
    }

    private static void KeeperOfFlame()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var m = (Minion)Add(p, "CS2_182"); var s = Add(p, "CS2_008");
        Cast(g, p, "FIR_928");
        Check(m.AttackDamage == 7 && m.Health == 8, "+3/+3");
        for (int i = 0; i < 6 && m.Zone == p.HandZone; i++) End(g);
        Check(m.Zone != p.HandZone && s.Zone == p.HandZone, "minion destroyed in 3 turns, spell kept");
    }

    private static void Conflagrate()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var yeti = Summon(p.Opponent, "CS2_182");
        int theirs = p.Opponent.HandZone.Count, mine = p.HandZone.Count;
        Cast(g, p, "FIR_954", yeti);
        Check(yeti.IsDead || yeti.Zone != p.Opponent.BoardZone, "5 damage kills");
        Check(p.Opponent.HandZone.Count == theirs + 1 && p.HandZone.Count == mine, "its owner draws");
    }

    private static void WebHarbinger()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var harbinger = Summon(p, "EDR_781");
        Check(p.BoardZone.Count == 1, "summoning it does nothing");
        Cast(g, p, "EDR_523", harbinger);
        Check(harbinger.Zone == p.HandZone, "returned to hand");
        var spider = p.BoardZone.Single(m => m.Card.Id == "EDR_523t");
        Check(spider.AttackDamage == 4 && spider.Health == 4 && spider.HasStealth, "4/4 Stealth Spider");
        Check(p.BoardZone.Count(m => m.Card.Id != "EDR_523t" && m.Card.Cost == 2) == 2, "Harbinger summoned two 2-Cost minions: " + p.BoardZone.Count);
    }

    private static void Webweaver()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Cast(g, p, "EDR_540");
        int hand = p.HandZone.Count;
        Cast(g, p, "CS2_182");
        Check(p.HandZone.Count == hand, "first Yeti: no draw");
        Cast(g, p, "CS2_182");
        Check(p.HandZone.Count == hand + 1, "second Yeti: draw");
        Cast(g, p, "EDR_540");
        Check(p.HandZone.Count == hand + 2, "a second Webweaver is another minion already played: the first draws");
    }

    private static void GroveShaper()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Summon(p, "EDR_271");
        Cast(g, p, "CS2_008", p.Opponent.Hero);
        Check(p.BoardZone.Count == 1, "an Arcane spell: nothing");
        Cast(g, p, "CS2_013");
        var treant = p.BoardZone.SingleOrDefault(m => m.Card.Id == "EDR_271t");
        Check(treant != null && treant.AttackDamage == 2 && treant.Health == 2, "Nature spell: a 2/2 Treant");
        int hand = p.HandZone.Count; Kill(g, treant);
        Check(p.HandZone.Count == hand + 1 && p.HandZone.Last().Card[GameTag.SPELL_SCHOOL] == 4, "its Deathrattle gives a Nature spell");
    }

    private static void ScorchingWinds()
    {
        var g = New(); var p = g.Player1;
        var yeti = Summon(p.Opponent, "CS2_182");
        Cast(g, p, "FIR_910", yeti);
        Check(yeti.Damage == 3, "no Fire spell: 3");
        var fireball = Add(p, "CS2_029"); var hero = p.Opponent.Hero;
        Cast(g, p, "FIR_910", hero);
        Check(hero.Damage == 6 && fireball.Zone != p.HandZone, "discards the Fire spell for 6");
    }

    private static void FlamesOfTheFirelord()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var a = Summon(p.Opponent, "EDR_471");
        Cast(g, p, "FIR_923");
        Check(a.Damage == 4, "4 without an 8-Cost card: " + a.Damage);
        Add(p, "EDR_453");
        Cast(g, p, "FIR_923");
        Check(a.Damage == 12, "8 while holding one: " + a.Damage);
    }

    private static void SearingReflection()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Cast(g, p, "FIR_941");
        var copy = p.BoardZone.Single();
        Check(copy.Card.Id == "CS2_182" && copy.AttackDamage == 8 && copy.Health == 8 && copy.HasDivineShield, "8/8 Divine Shield copy");
        Check(p.HandZone.Count(c => c.Card.Id == "CS2_182") == 1, "the drawn minion stays in hand");
    }

    private static void SigilOfCinder()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Cast(g, p, "FIR_902");
        Check(p.Opponent.Hero.Damage == 0, "nothing yet");
        End(g);
        Check(p.Opponent.Hero.Damage == 0, "not at the opponent's turn start");
        End(g);
        Check(p.Opponent.Hero.Damage == 6, "6 at your next turn start");
        End(g); End(g);
        Check(p.Opponent.Hero.Damage == 6, "only once");
    }

    private static void BroodKeeper()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Cast(g, p, "EDR_457");
        Check(p.Hero.Weapon == null, "no Dragon: no weapon");
        Add(p, "EDR_453");
        Cast(g, p, "EDR_457");
        Check(p.Hero.Weapon != null && p.Hero.Weapon.AttackDamage == 2 && p.Hero.Weapon.Durability == 2, "2/2 Sword");
    }

    private static void AshleafPixie()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var plain = (Minion)Cast(g, p, "FIR_961");
        Check(!plain.HasDivineShield && !plain.HasLifeSteal, "no 5-Cost spell");
        Add(p, "EDR_232");
        var pixie = (Minion)Cast(g, p, "FIR_961");
        Check(pixie.HasDivineShield && pixie.HasLifeSteal, "Divine Shield and Lifesteal");
    }

    private static void AnimatedMoonwell()
    {
        var g = New(); var p = g.Player1;
        var well = Summon(p, "EDR_254");
        Cast(g, p, "CS2_029", p.Opponent.Hero);
        Check(well.AttackDamage == 5, "+4 from Fireball: " + well.AttackDamage);
    }

    private static void Broll()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Summon(p, "EDR_853");
        Cast(g, p, "CS2_029", p.Opponent.Hero);
        Check(p.BoardZone.Count == 2 && p.BoardZone[1].Card.Id is "NEW1_032" or "NEW1_033" or "NEW1_034", "an Animal Companion: " + p.BoardZone[p.BoardZone.Count - 1].Card.Id);
    }

    private static void MotherDuck()
    {
        var g = New(); var p = g.Player1;
        Cast(g, p, "EDR_492");
        var ducks = p.BoardZone.Where(m => m.Card.Id != "EDR_492").ToArray();
        Check(ducks.Length == 3 && ducks.All(d => d.AttackDamage == 1 && d.Health == 1 && d[GameTag.RUSH] == 1), "three 1/1 Rush Ducklings");
    }

    private static void WeaverOfTheCycle()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var yeti = Summon(p.Opponent, "CS2_182");
        var plain = Add(p, "EDR_472"); p.BaseMana = 10; p.UsedMana = 0;
        Check(!p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == plain.Id && t.Target != null), "no target without a 5-Cost spell");
        Free(g, p, plain);
        Add(p, "EDR_232");
        Cast(g, p, "EDR_472", yeti);
        Check(yeti.Damage == 3, "3 damage while holding one");
    }

    private static void Tyrande()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Cast(g, p, "EDR_464");
        for (int i = 0; i < 4; i++) Cast(g, p, "CS2_008", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 7, "2+2+2+1: " + p.Opponent.Hero.Damage);
    }

    private static void Ohnahra()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        int deck = p.DeckZone.Count;
        Summon(p, "EDR_031");
        End(g);
        Check(p.BoardZone.Count(m => m.Card.Id == "CS2_182") == 3 && p.DeckZone.Count == deck - 3, "three Yetis played from the deck");
    }

    private static void HopefulDryad()
    {
        var g = New(); var p = g.Player1;
        Cast(g, p, "EDR_001");
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id is "DREAM_01" or "DREAM_02" or "DREAM_03" or "DREAM_04" or "DREAM_05", "one Dream card: " + p.HandZone.FirstOrDefault()?.Card.Id);
    }

    private static void ArchdruidOfThorns()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Kill(g, Summon(p, "EDR_978"));
        int bottoms = p.DeckZone.Count(c => c.Card.Id == "EDR_978");
        var druid = (Minion)Cast(g, p, "EDR_491");
        Kill(g, druid);
        Check(p.DeckZone.Count(c => c.Card.Id == "EDR_978") == bottoms + 1, "gained Meadowstrider's Deathrattle");
        End(g); End(g);
        var later = (Minion)Cast(g, p, "EDR_491"); int deck = p.DeckZone.Count;
        Kill(g, later);
        Check(p.DeckZone.Count == deck, "only this turn's deaths");
    }

    private static void EmberscarredWhelp()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Cast(g, p, "FIR_927");
        Check(p.Choice != null && p.Choice.Choices.Count == 3 && p.Choice.Choices.All(id => g.IdEntityDic[id].Card.Cost == 5), "Discover three 5-Cost cards");
        int pick = p.Choice.Choices[0];
        B16TimersMiscProof.Answer(g);
        Check(p.HandZone.Any(c => c.Id == pick), "the pick goes to hand");
        End(g); End(g);
        Check(p.RemainingMana == p.BaseMana + 1, "one extra crystal next turn: " + p.RemainingMana + "/" + p.BaseMana);
        End(g); End(g);
        Check(p.RemainingMana == p.BaseMana, "next turn only");
    }
}
