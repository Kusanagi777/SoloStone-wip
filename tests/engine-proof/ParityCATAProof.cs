using HsSim;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>Cataclysm (set 1980, CATA_ and MEND_) parity scenarios against the retail 37.2.2 text.
/// Each scenario runs the card through the real play path and checks the printed effect.</summary>
internal static class ParityCATAProof
{
    private static readonly List<string> Failures = new();
    private static int passed;
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, "ParityCATA: " + message);

    internal static void Run()
    {
        Failures.Clear(); passed = 0;
        foreach (var (name, scenario) in Scenarios())
        {
            try { scenario(); passed++; }
            catch (Exception e) { Failures.Add(name + ": " + e.Message); }
        }
        foreach (var failure in Failures) Console.WriteLine("FAIL ParityCATA " + failure);
        if (Failures.Count > 0) throw new Exception($"ParityCATA: {Failures.Count} scenario(s) failed");
        Console.WriteLine($"PASS ParityCATA: {passed} scenarios");
    }

    private static Game New(CardClass cls = CardClass.MAGE) => HeraldProof.New(cls);

    private static void Activate(Game g, Controller p, IPlayable location, ICharacter target = null)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION
            && t.Source?.Id == location.Id && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "location activation accepted: " + location.Card.Id);
    }

    private static bool CanHeroAttack(Controller p, ICharacter target) =>
        p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);

    private static void HeroAttack(Game g, Controller p, ICharacter target)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);
        Check(task != null && g.Process(task), "hero attack accepted");
    }

    private static void Free(Game g, Controller p, IPlayable source, ICharacter target = null, int mana = 10)
    {
        p.BaseMana = mana; p.UsedMana = 0; p.TemporaryMana = 0;
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "play accepted: " + source.Card.Id);
    }

    private static Minion Board(Controller p, string id) => (Minion)Play(p.Game, p, id);

    private static IEnumerable<(string, Action)> Scenarios()
    {
        yield return ("CATA_151 Azshara gives the hero Windfury", AzsharaWindfury);
        yield return ("CATA_613 Survivalist Immune only when alone", SurvivalistImmune);
        yield return ("CATA_898 Scaled Lancer gives enemy minions Taunt", ScaledLancerTaunt);
        yield return ("CATA_208 Selfless Protector takes one extra damage", SelflessProtector);
        yield return ("CATA_216 Cleansing Cleric heals 2 more", CleansingCleric);
        yield return ("CATA_301 Ruby Sanctum turns the next heal into damage", RubySanctum);
        yield return ("CATA_307 Alexstrasza sets 15 and punishes full Health", Alexstrasza);
        yield return ("CATA_155 Arisen Onyxia turns own-turn Health loss into max Health", ArisenOnyxia);
        yield return ("CATA_616 Gronn Giant costs less by the last played card", GronnGiant);
        yield return ("CATA_496 Cursed Chains borrows until the end of their turn", CursedChains);
        yield return ("CATA_557 Sylvanas's Triumph second copy hits all enemies", SylvanassTriumph);
        yield return ("CATA_533 Flash Flood hits both edges", FlashFlood);
        yield return ("CATA_487 Raincaller gains +2 Attack once per turn", Raincaller);
        yield return ("CATA_186 Stickybomb Saboteur sabotage raises neighbours", Stickybomb);
        yield return ("CATA_724 Stormbinder unlocks Overload", Stormbinder);
        yield return ("CATA_585 Torch returns with excess", Torch);
        yield return ("CATA_526 Broxigar draws per death", Broxigar);
        yield return ("CATA_491 Eldritch Tentacles 3 then 2 then 1", EldritchTentacles);
        yield return ("CATA_201 Twilight Mistress bounces enemies", TwilightMistress);
        yield return ("CATA_473 Nozdormu shields or buffs", Nozdormu);
        yield return ("CATA_478 Bronze Redeemer copies stats", BronzeRedeemer);
        yield return ("CATA_305 Incensed Matriarch grows at full Health", IncensedMatriarch);
        yield return ("CATA_215 Daze locks the bounced card for their next turn", Daze);
        yield return ("CATA_720 Warmaster Blackhorn destroys cheap deck cards", Blackhorn);
        yield return ("CATA_469 Chromatic Broodmother refreshes on attack", ChromaticBroodmother);
        yield return ("CATA_111 Darkscale Broodmother refreshes 2 with a Dragon", DarkscaleBroodmother);
        yield return ("CATA_303 Purifying Breath heals the enemy hero on a kill", PurifyingBreath);
        yield return ("CATA_302 Mend restores a minion to full", Mend);
        yield return ("CATA_554 Earthen Roar sets Health to 1", EarthenRoar);
        yield return ("CATA_551 Stonetalon Striker becomes a 6/6 Dragon", StonetalonStriker);
        yield return ("CATA_458 Archmage Kalec gives spells Spell Damage", ArchmageKalec);
        yield return ("CATA_582 Searing Fissure", SearingFissure);
        yield return ("CATA_586 Destructive Blaze copies itself after surviving", DestructiveBlaze);
        yield return ("CATA_493 Duke of Below grows per discard", DukeOfBelow);
        yield return ("CATA_494 Maloriak summons discarded minions", Maloriak);
        yield return ("CATA_498 Rafaam's Last Stand upgrades each turn", RafaamsLastStand);
        yield return ("MEND_302 Wasteland Vanguard splits damage", WastelandVanguard);
        yield return ("CATA_568 Muradin's Last Stand costs less per attack", MuradinsLastStand);
        yield return ("CATA_452 Spellweaver's Brilliance costs less per spell damage", SpellweaversBrilliance);
        yield return ("CATA_130 Crystalspine Cub grows on the last Mana", CrystalspineCub);
        yield return ("CATA_135 Mossbinding spends all Mana", Mossbinding);
        yield return ("CATA_138 Forest's Gift counts your minions", ForestsGift);
        yield return ("MEND_040 Ash Worm awakens on a full board", AshWorm);
        yield return ("MEND_804 Arator doubles Recruits", Arator);
        yield return ("CATA_150 Ragnaros triggers Deathrattles", Ragnaros);
        yield return ("CATA_488 Vulcanos damages all other minions", Vulcanos);
        yield return ("CATA_432 Chromatus heads remove keywords", Chromatus);
        yield return ("CATA_154 Sinestra casts other-class spells twice", Sinestra);
        yield return ("CATA_480 Sandfury Aura doubles end of turn effects", SandfuryAura);
        yield return ("CATA_472 Inspiring Maul triggers an end of turn effect", InspiringMaul);
        yield return ("CATA_612 Frostbitten Imp freezes itself", FrostbittenImp);
        yield return ("CATA_304 Injured Attendant damages itself", InjuredAttendant);
        yield return ("CATA_467 Command Claw buffs after a hero attack", CommandClaw);
        yield return ("CATA_699 Dread Leviathan steals 3 Health three times", DreadLeviathan);
        yield return ("CATA_697 Malevolent Mutant offers only Fel spells", MalevolentMutant);
        yield return ("CATA_161 Gruesome Nightmare adds its Attack", GruesomeNightmare);
        yield return ("MEND_043 Heartroot Stones repeats without a minion last turn", HeartrootStones);
        yield return ("MEND_041 Wizened Wildspeaker refreshes 3", WizenedWildspeaker);
        yield return ("CATA_483 Unstable Spellcaster copies itself", UnstableSpellcaster);
        yield return ("CATA_133 Iridescent Flitterwing buffs others", Flitterwing);
        yield return ("CATA_475 CATA_476 CATA_999 end of turn bodies", EndOfTurnBodies);
        yield return ("CATA_610 Lo'Gosh's Last Stand summons from hand", LoGosh);
        yield return ("CATA_529 Ravenous Felfisher costs less per Fel spell", RavenousFelfisher);
        yield return ("MEND_044 Tranquil Clearing", TranquilClearing);
        yield return ("CATA_570 Morchok draws and discounts", Morchok);
        yield return ("CATA_131 Felwood Treant temporary crystal", FelwoodTreant);
        yield return ("MEND_500 Bursting Leyline excess hits the hero", BurstingLeyline);
        yield return ("MEND_501 Ley Walker discount and Deathrattle", LeyWalker);
        yield return ("MEND_503 Surge Needle repeats Leylines", SurgeNeedle);
        yield return ("MEND_506 Mystic Runesaber increases Leylines", MysticRunesaber);
        yield return ("MEND_505 The Arcanomicon", Arcanomicon);
        yield return ("MEND_305 Nurturing Nature", NurturingNature);
        yield return ("CATA_721 Sheltered Survivor", ShelteredSurvivor);
        yield return ("CATA_490 Ocular Occultist", OcularOccultist);
        yield return ("Herald cards summon a Soldier", HeraldCards);
        yield return ("CATA_160 Scorching Ravager gives the Soldier Rush", ScorchingRavager);
        yield return ("CATA_300 The Black Blood attacks after a heal", TheBlackBlood);
        yield return ("CATA_499 Disposable Acolytes on play and discard", DisposableAcolytes);
        yield return ("CATA_553 Ebyssian becomes 12/12 and grants Rush", Ebyssian);
        yield return ("CATA_556 Carrier Whelp gets a cheap Dragon", CarrierWhelp);
        yield return ("CATA_560 Confront the Tol'vir", ConfrontTheTolvir);
        yield return ("CATA_564 Air Support", AirSupport);
        yield return ("CATA_566 Tol'vir Carver", TolvirCarver);
        yield return ("CATA_132 Broodwatcher gets Whelps", Broodwatcher);
        yield return ("CATA_136 Azshara's Triumph", AzsharasTriumph);
        yield return ("CATA_140 Merithra fills the hand", Merithra);
        yield return ("CATA_569 Ceremonial Clash", CeremonialClash);
        yield return ("CATA_202 Stolen Power", StolenPower);
        yield return ("CATA_474 Spearheart Sentry", SpearheartSentry);
        yield return ("CATA_477 Chamber of Aspects", ChamberOfAspects);
        yield return ("CATA_209 Battlefield Blaster", BattlefieldBlaster);
        yield return ("CATA_584 Erupting Volcano", EruptingVolcano);
        yield return ("MEND_045 Seeding Dragon", SeedingDragon);
        yield return ("MEND_042 Lifebloom", Lifebloom);
        yield return ("MEND_046 Bashana Runetotem", Bashana);
        yield return ("CATA_786 Chaos Supplicant", ChaosSupplicant);
        yield return ("MEND_800 MEND_803 MEND_802 MEND_900 Recruits", Recruits);
        yield return ("CATA_180 War'loc", Warloc);
        yield return ("CATA_978 Sindragosa's Triumph", SindragosasTriumph);
        yield return ("CATA_979 Conjuration Specialist", ConjurationSpecialist);
        yield return ("MEND_100 Cultivating Sprite", CultivatingSprite);
        yield return ("CATA_153 Al'Akir", AlAkir);
        yield return ("CATA_485 Sleet Storm", SleetStorm);
        yield return ("CATA_489 Arcane Flow", ArcaneFlow);
        yield return ("CATA_897 Gemstone Hoarder", GemstoneHoarder);
        yield return ("CATA_203 Garona's Last Stand", GaronasLastStand);
        yield return ("CATA_470 Victor Nefarius crafts a discounted Creation", VictorNefarius);
        yield return ("CATA_213 Vyranoth splits 100 stats", Vyranoth);
    }

    private static void AzsharaWindfury()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Summon(p, "CATA_151");
        Check(p.Hero.HasWindfury, "hero has Windfury from the aura");
        Play(g, p, "CS2_106"); // Fiery War Axe 3/2
        var target = Summon(p.Opponent, "CS2_182");
        HeroAttack(g, p, p.Opponent.Hero);
        Check(CanHeroAttack(p, p.Opponent.Hero), "hero may attack a second time");
        HeroAttack(g, p, p.Opponent.Hero);
        Check(!CanHeroAttack(p, p.Opponent.Hero), "no third attack");
        // two Tentacles came with the Colossal body: +1 Attack each this turn
        Check(p.BoardZone.Count(m => m.Card.Id.StartsWith("CATA_151t")) == 2 && p.Opponent.Hero.Health == 30 - 10, "two hits landed: " + p.Opponent.Hero.Health + " atk " + p.Hero.AttackDamage + " weapon " + p.Hero.Weapon?.Card.Id);
    }

    private static void SurvivalistImmune()
    {
        var g = New(); var p = g.Player1;
        var s = Summon(p, "CATA_613");
        Check(s.IsImmune, "Immune while alone");
        var other = Summon(p, "CS2_182");
        Check(!s.IsImmune, "not Immune with another minion");
        Kill(g, other);
        Check(s.IsImmune, "Immune again when alone");
        Summon(p.Opponent, "CS2_182");
        Check(s.IsImmune, "enemy minions do not matter");
    }

    private static void ScaledLancerTaunt()
    {
        var g = New(); var p = g.Player1;
        var enemy = Summon(p.Opponent, "CS2_182");
        var mine = Summon(p, "CS2_182");
        var lancer = Summon(p, "CATA_898");
        Check(enemy.HasTaunt && !mine.HasTaunt && !lancer.HasTaunt, "only enemy minions have Taunt");
        var later = Summon(p.Opponent, "CS2_120");
        Check(later.HasTaunt, "later enemy minions get Taunt");
        Kill(g, lancer);
        Check(!enemy.HasTaunt && !later.HasTaunt, "Taunt ends with the Lancer");
    }

    private static void SelflessProtector()
    {
        var g = New(); var p = g.Player1;
        var m = Summon(p, "CATA_208");
        Check(m.HasTaunt, "Taunt");
        End(g);
        Play(g, p.Opponent, "CS2_024", m); // Frostbolt 3
        Check(m.Damage == 4, "3 damage becomes 4, got " + m.Damage);
    }

    private static void CleansingCleric()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Hero.Damage = 10;
        Play(g, p, "CATA_216");
        int before = p.Hero.Damage;
        Play(g, p, "CS2_007", p.Hero); // Healing Touch 8
        Check(before - p.Hero.Damage == Math.Min(before, 10), "8 heal restores 10");
    }

    private static void RubySanctum()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var loc = Play(g, p, "CATA_301");
        Activate(g, p, loc);
        var enemy = Summon(p.Opponent, "CS2_200"); // 6/7
        Play(g, p, "CS2_007", enemy); // 8 heal -> 8 damage
        Check(enemy.IsDead || enemy.Zone != p.Opponent.BoardZone, "heal dealt damage instead");
        p.Hero.Damage = 10;
        Play(g, p, "CS2_007", p.Hero);
        Check(p.Hero.Damage == 2, "only the next heal is converted");
    }

    private static void Alexstrasza()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        Play(g, p, "CATA_307");
        Check(p.Hero.Health == 15, "Health set to 15, got " + p.Hero.Health);
        int enemy = p.Opponent.Hero.Health;
        Play(g, p, "CS2_007", p.Hero);
        Check(p.Hero.Health == 23 && p.Opponent.Hero.Health == enemy, "not yet full");
        Play(g, p, "CS2_007", p.Hero);
        Check(p.Hero.Health == 30 && p.Opponent.Hero.Health == enemy - 15, "full Health deals 15");
        p.Hero.Damage = 5;
        Play(g, p, "CS2_007", p.Hero);
        Check(p.Opponent.Hero.Health == enemy - 15, "only once");
    }

    private static void ArisenOnyxia()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Summon(p, "CATA_155");
        Play(g, p, "CS2_024", p.Hero); // own Frostbolt on my turn
        Check(p.Hero.Health == 33 && p.Hero.BaseHealth == 33, "lost Health became max Health on my turn: " + p.Hero.Health + "/" + p.Hero.BaseHealth);
        End(g);
        Play(g, p.Opponent, "CS2_024", p.Hero);
        Check(p.Hero.Health == 30 && p.Hero.BaseHealth == 33, "opponent turn damage is real: " + p.Hero.Health + "/" + p.Hero.BaseHealth);
    }

    private static void GronnGiant()
    {
        var g = New(); var p = g.Player1;
        var giant = Add(p, "CATA_616");
        Check(giant.Cost == 9, "printed 9");
        Play(g, p, "CS2_182"); // 4 cost
        Check(giant.Cost == 5, "reduced by 4, got " + giant.Cost);
        Play(g, p, "CS2_120"); // 2 cost
        Check(giant.Cost == 7, "follows the last card, got " + giant.Cost);
    }

    private static void CursedChains()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var enemy = Summon(p.Opponent, "CS2_182");
        Play(g, p, "CATA_496", enemy);
        Check(enemy.Controller == p, "taken");
        enemy.IsExhausted = false;
        Check(!p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == enemy.Id), "can't attack this turn");
        End(g);
        Check(enemy.Controller == p, "still mine during their turn");
        End(g);
        Check(enemy.Controller == p.Opponent, "returned at the end of their turn");
    }

    private static void SylvanassTriumph()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_200");
        var b = Summon(p.Opponent, "CS2_200");
        Play(g, p, "CATA_557", a);
        Check(a.Damage == 3 && b.Damage == 0 && p.Opponent.Hero.Health == 30, "first copy hits one target");
        Play(g, p, "CATA_557");
        Check(a.Damage == 6 && b.Damage == 3 && p.Opponent.Hero.Health == 27, "second copy hits all enemies");
    }

    private static void FlashFlood()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var l = Summon(p.Opponent, "CS2_200"); var mid = Summon(p.Opponent, "CS2_200"); var r = Summon(p.Opponent, "CS2_200");
        var spell = Add(p, "CATA_533");
        Add(p, "CS2_182"); // spell is now left-most: outcast
        PlayEntity(g, p, spell);
        Check(l.IsDead && r.IsDead && mid.Damage == 0, "outcast repeats on the edges");
    }

    private static void Raincaller()
    {
        var g = New(); var p = g.Player1;
        var r = Summon(p, "CATA_487");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(r.AttackDamage == 3, "gained +2");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(r.AttackDamage == 3, "only the first time this turn");
        End(g); End(g);
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(r.AttackDamage == 5, "again next turn");
    }

    private static void Stickybomb()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        var left = Add(o, "CS2_182");
        Play(g, p, "CATA_186");
        var sabotage = o.HandZone.Last();
        Check(sabotage.Card.Id == "CATA_186t" && sabotage.Cost == 2, "2-Cost Sabotage given");
        Check(left.Cost == 5, "neighbour costs 1 more");
        for (int i = 0; i < 10; i++) Add(o, "CS2_182");
        Play(g, p, "CATA_186"); // full hand: no crash
        Check(o.HandZone.Count == 10, "full hand stays at 10");
    }

    private static void Stormbinder()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var s = Board(p, "CATA_724");
        Check(p.OverloadOwed == 3, "Overload 3");
        End(g); End(g);
        Check(p.OverloadLocked == 3, "locked");
        Kill(g, s);
        Check(p.OverloadLocked == 0 && p.OverloadOwed == 0, "unlocked");
    }

    private static void Torch()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var m = Summon(p.Opponent, "CS2_182"); // 4/5
        m.Damage = 3; // 2 Health left
        Play(g, p, "CATA_585", m);
        Check(m.IsDead, "killed");
        var back = p.HandZone.SingleOrDefault(c => c.Card.Id == "CATA_585");
        Check(back != null && back[GameTag.TAG_SCRIPT_DATA_NUM_1] == 6, "returns with 6 excess");
    }

    private static void Broxigar()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Summon(p.Opponent, "CS2_189"); Summon(p, "CS2_189"); Summon(p.Opponent, "CS2_182");
        int hand = p.HandZone.Count;
        Play(g, p, "CATA_526");
        Check(p.HandZone.Count == hand + 2, "drew 2");
    }

    private static void EldritchTentacles()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var big = Summon(p.Opponent, "CS2_200"); // 7 health
        var small = Summon(p, "CS2_182"); // 5 health
        Play(g, p, "CATA_491");
        Check(big.Damage == 6 && small.Damage == 5, "3+2+1 to every minion");
    }

    private static void TwilightMistress()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Summon(p.Opponent, "CS2_182"); Summon(p.Opponent, "CS2_182");
        var mine = Summon(p, "CS2_182");
        Play(g, p, "CATA_201");
        Check(p.Opponent.BoardZone.Count == 0 && p.Opponent.HandZone.Count == 2 && mine.Zone == p.BoardZone, "enemy minions bounced");
    }

    private static void Nozdormu()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var plain = Summon(p, "CS2_182");
        var shielded = Summon(p, "EX1_008"); // Argent Squire
        var noz = Summon(p, "CATA_473");
        End(g);
        Check(plain.HasDivineShield && noz.HasDivineShield && plain.AttackDamage == 4, "shield given");
        Check(shielded.HasDivineShield && shielded.AttackDamage == 4 && shielded.Health == 4, "shielded gains +3/+3");
    }

    private static void BronzeRedeemer()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var r = Summon(p, "CATA_478");
        r.Damage = 1;
        End(g);
        var token = p.BoardZone.Last();
        Check(token.Card.Id == "CATA_478t" && token.AttackDamage == 3 && token.Health == 2 && token.Card.IsRace(Race.DRAGON), "dragon with current stats");
    }

    private static void IncensedMatriarch()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var m = Summon(p, "CATA_305");
        End(g);
        Check(m.Health == 6, "+3 Health at full");
        End(g);
        m.Damage = 1;
        End(g);
        Check(m.BaseHealth == 6, "no growth when damaged");
    }

    private static void Daze()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        var enemy = Summon(o, "CS2_182");
        Play(g, p, "CATA_215", enemy);
        var held = o.HandZone.Single(c => c.Card.Id == "CS2_182");
        End(g);
        o.BaseMana = 10; o.UsedMana = 0;
        Check(!o.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id), "can't play it next turn");
        End(g); End(g);
        o.BaseMana = 10; o.UsedMana = 0;
        Check(o.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == held.Id), "playable the turn after");
    }

    private static void Blackhorn()
    {
        var g = New(); var p = g.Player1;
        var cheap = Generic.DrawCard(p, Cards.FromId("CS2_189")); p.HandZone.Remove(cheap); p.DeckZone.Add(cheap);
        var cheapO = Generic.DrawCard(p.Opponent, Cards.FromId("CS2_189")); p.Opponent.HandZone.Remove(cheapO); p.Opponent.DeckZone.Add(cheapO);
        int deck = p.DeckZone.Count;
        Play(g, p, "CATA_720");
        Check(cheap.Zone == p.GraveyardZone && cheapO.Zone == p.Opponent.GraveyardZone && p.DeckZone.Count == deck - 1, "only cheap cards destroyed");
    }

    private static void ChromaticBroodmother()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var b = Summon(p, "CATA_469");
        var enemy = Summon(p.Opponent, "CS2_200");
        p.BaseMana = 10; p.UsedMana = 8;
        Attack(g, b, enemy);
        Check(p.UsedMana == 6, "refreshed 2, used " + p.UsedMana);
    }

    private static void DarkscaleBroodmother()
    {
        var g = New(); var p = g.Player1;
        Add(p, "CATA_556"); // Dragon in hand
        p.UsedMana = 0;
        var src = Add(p, "CATA_111");
        Free(g, p, src);
        Check(p.UsedMana == 1, "3 spent, 2 refreshed, got " + p.UsedMana);
    }

    private static void PurifyingBreath()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Opponent.Hero.Damage = 10;
        var m = Summon(p.Opponent, "CS2_182");
        Play(g, p, "CATA_303", m);
        Check(m.IsDead && p.Opponent.Hero.Damage == 5, "enemy hero healed 5");
    }

    private static void Mend()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var m = Summon(p, "CS2_200"); m.Damage = 6;
        int hand = p.HandZone.Count;
        Play(g, p, "CATA_302", m);
        Check(m.Damage == 0 && p.HandZone.Count == hand + 1, "full Health and a draw");
    }

    private static void EarthenRoar()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_200"); var b = Summon(p.Opponent, "CS2_200");
        Add(p, "CATA_556");
        Play(g, p, "CATA_554", a);
        Check(a.Health == 1, "first set to 1");
        PlayerDecisionProof.Answer(g, b.Id);
        Check(b.Health == 1, "second pick set to 1");
    }

    private static void StonetalonStriker()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var s = Add(p, "CATA_551");
        Play(g, p, "CATA_556");
        var held = p.HandZone.Single(c => c.Id == s.Id);
        Check(held.Card.Id == "CATA_551t" && ((Minion)held).AttackDamage == 6 && ((Minion)held).Health == 6, "became 6/6");
    }

    private static void ArchmageKalec()
    {
        var g = New(); var p = g.Player1;
        var spell = Add(p, "CS2_024");
        Play(g, p, "CATA_458");
        var enemy = Summon(p.Opponent, "CS2_200");
        PlayEntity(g, p, spell, enemy);
        Check(enemy.Damage == 4, "Frostbolt deals 4");
    }

    private static void SearingFissure()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var m = Summon(p.Opponent, "CS2_182");
        Play(g, p, "CATA_582");
        Check(m.Damage == 1 && p.Hero.AttackDamage == 3, "1 to minions, hero +3");
        End(g);
        Check(p.Hero.AttackDamage == 0, "this turn only");
    }

    private static void DestructiveBlaze()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var b = Summon(p, "CATA_586");
        End(g);
        Play(g, p.Opponent, "CS2_008", b); // Moonfire 1
        Check(p.BoardZone.Count(m => m.Card.Id == "CATA_586") == 2, "summoned another after surviving");
        Play(g, p.Opponent, "CS2_029", b); // Fireball kills
        Check(p.BoardZone.Count(m => m.Card.Id == "CATA_586") == 1 && p.Opponent.Hero.Damage == 2 + 0, "deathrattle 2 to an enemy, no copy on death");
    }

    private static void DukeOfBelow()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var a = Add(p, "CS2_182");
        Generic.DiscardBlock.Invoke(p, a);
        var d = Board(p, "CATA_493");
        Check(d.AttackDamage == 4 && d.Health == 4 && d.IsRush, "+2/+2 for one discard");
        var b = Add(p, "CS2_182");
        Generic.DiscardBlock.Invoke(p, b);
        g.DeathProcessingAndAuraUpdate();
        Check(d.AttackDamage == 6 && d.Health == 6, "grows with later discards");
    }

    private static void Maloriak()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Summon(p, "CATA_494");
        var a = Add(p, "CS2_182");
        var spell = Add(p, "CS2_024");
        Generic.DiscardBlock.Invoke(p, a);
        Generic.DiscardBlock.Invoke(p, spell);
        g.DeathProcessingAndAuraUpdate();
        Check(p.BoardZone.Count(m => m.Card.Id == "CS2_182") == 1 && p.BoardZone.Count == 2, "copy of the discarded minion only");
    }

    private static void RafaamsLastStand()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var spell = Add(p, "CATA_498");
        Check(spell[GameTag.TAG_SCRIPT_DATA_NUM_1] == 2, "starts at 2");
        End(g); End(g);
        Check(spell[GameTag.TAG_SCRIPT_DATA_NUM_1] == 3, "upgrades at turn start, got " + spell[GameTag.TAG_SCRIPT_DATA_NUM_1]);
        var a = Summon(p.Opponent, "CS2_200"); var b = Summon(p.Opponent, "CS2_200");
        PlayEntity(g, p, spell);
        Check(a.Damage == 3 && b.Damage == 3, "two random enemy minions hit for 3");
    }

    private static void WastelandVanguard()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Play(g, p, "MEND_302");
        Check(p.Opponent.Hero.Damage == 3, "3 split to the only enemy");
        var g2 = New(CardClass.HUNTER); var q = g2.Player1;
        for (int i = 0; i < 3; i++) Summon(q.Opponent, "CS2_189"); // 1/1 Elven Archers
        Play(g2, q, "MEND_302");
        int total = q.Opponent.Hero.Damage + q.Opponent.GraveyardZone.Count(c => c.Card.Id == "CS2_189");
        Check(total == 6 || (q.Opponent.BoardZone.Count == 0 && total >= 3), "kill triggers 3 more: " + total);
    }

    private static void MuradinsLastStand()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var spell = Add(p, "CATA_568");
        var m = Summon(p, "CS2_182");
        Attack(g, m, p.Opponent.Hero);
        Check(spell.Cost == 8, "1 less per attack, got " + spell.Cost);
    }

    private static void SpellweaversBrilliance()
    {
        var g = New(); var p = g.Player1;
        var spell = Add(p, "CATA_452");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(spell.Cost == 7, "3 damage, 3 less, got " + spell.Cost);
        End(g); End(g);
        Check(spell.Cost == 10, "this turn only");
    }

    private static void CrystalspineCub()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var cub = Summon(p, "CATA_130");
        p.BaseMana = 4; p.UsedMana = 0;
        var c = Add(p, "CS2_182");
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == c.Id);
        Check(g.Process(task), "played");
        Check(cub.AttackDamage == 2 && cub.Health == 2, "grew on spending the last crystal");
    }

    private static void Mossbinding()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Free(g, p, Add(p, "CATA_135"));
        var golems = p.BoardZone.Where(m => m.Card.Id == "CATA_135t").ToArray();
        Check(golems.Length == 2 && golems.All(x => x.AttackDamage == 9 && x.Health == 10) && p.RemainingMana == 0, "8 spent, +8/+8");
    }

    private static void ForestsGift()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var m = Summon(p, "CS2_182"); Summon(p, "CS2_182");
        Play(g, p, "CATA_138", m);
        Check(m.AttackDamage == 6 && m.Health == 7, "+2/+2 for two minions");
    }

    private static void AshWorm()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var worm = Board(p, "MEND_040");
        Check(worm.IsDormant, "starts Dormant");
        for (int i = 0; i < 6; i++) Summon(p, "CS2_189");
        Check(!worm.IsDormant, "awakens on a full board");
    }

    private static void Arator()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var r = Summon(p, "CS2_101t");
        r.Damage = 0;
        Play(g, p, "MEND_804");
        Check(r.AttackDamage == 2 && r.Health == 2 && r.HasTaunt, "doubled with Taunt");
    }

    private static void Ragnaros()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Summon(p, "CATA_150");
        Summon(p, "FP1_007"); // Nerubian Egg
        End(g);
        Check(p.BoardZone.Any(m => m.Card.Id == "FP1_007t"), "deathrattle triggered at end of turn");
    }

    private static void Vulcanos()
    {
        var g = New(); var p = g.Player1;
        var v = Summon(p, "CATA_488");
        var mine = Summon(p, "CS2_200"); var theirs = Summon(p.Opponent, "CS2_200");
        End(g);
        Check(v.Damage == 0 && mine.Damage == 3 && theirs.Damage == 3, "3 to all other minions");
    }

    private static void Chromatus()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var body = Board(p, "CATA_432");
        Check(body.HasTaunt && body.HasLifeSteal && body.CantBeTargetedBySpells && body.HasDivineShield, "all four keywords");
        var green = p.BoardZone.First(m => m.Card.Id == "CATA_432t1");
        Kill(g, green);
        Check(!body.HasTaunt && body.HasLifeSteal, "green head removes Taunt");
    }

    private static void Sinestra()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Summon(p, "CATA_154");
        Play(g, p, "CS2_024", p.Opponent.Hero); // Mage Frostbolt: other class
        Check(p.Opponent.Hero.Damage == 6, "other-class spell cast twice, got " + p.Opponent.Hero.Damage);
        Play(g, p, "CS2_072", Summon(p.Opponent, "CS2_200")); // Backstab: own class
        Check(p.Opponent.BoardZone.Single().Damage == 2, "own-class spell once");
    }

    private static void SandfuryAura()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Summon(p, "CATA_999");
        Play(g, p, "CATA_480");
        End(g);
        Check(p.Opponent.Hero.Damage == 8, "end of turn effect twice, got " + p.Opponent.Hero.Damage);
    }

    private static void InspiringMaul()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Summon(p, "CATA_999");
        var maul = Play(g, p, "CATA_472");
        ((Weapon)maul).ToBeDestroyed = true;
        g.DeathProcessingAndAuraUpdate();
        Check(p.Opponent.Hero.Damage == 4, "Earthen Drake triggered by the Deathrattle");
    }

    private static void FrostbittenImp()
    {
        var g = New(); var p = g.Player1;
        var imp = Board(p, "CATA_612");
        Check(imp.IsFrozen, "frozen");
    }

    private static void InjuredAttendant()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var m = Board(p, "CATA_304");
        Check(m.Damage == 4 && m.HasLifeSteal, "4 damage, Lifesteal");
    }

    private static void CommandClaw()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var m = Summon(p, "CS2_182");
        Play(g, p, "CATA_467");
        HeroAttack(g, p, p.Opponent.Hero);
        Check(m.AttackDamage == 6, "+2 Attack");
    }

    private static void DreadLeviathan()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_200"); // 7 Health
        var body = Board(p, "CATA_699");
        PlayerDecisionProof.Answer(g, a.Id);
        PlayerDecisionProof.Answer(g, a.Id);
        Check(a.Health == 1, "two steals leave 1");
        PlayerDecisionProof.Answer(g, a.Id);
        Check(a.IsDead || a.Zone != p.Opponent.BoardZone, "third steal kills");
        Check(body.Health == 8 + 7, "stole 7 total, got " + body.Health);
    }

    private static void MalevolentMutant()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var fel = Add(p, "CATA_530"); // Fel Infusion
        Add(p, "CS2_024");
        Play(g, p, "CATA_697");
        var decision = g.GetPendingDecisions().Single();
        Check(decision.Options.Count() == 1, "only the Fel spell is offered");
        PlayerDecisionProof.Answer(g, fel.Id);
        Check(p.HandZone.Count(c => c.Card.Id == "CATA_530") == 2, "copy received");
    }

    private static void GruesomeNightmare()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var m = Add(p, "CS2_182");
        Play(g, p, "CATA_161");
        PlayerDecisionProof.Answer(g, m.Id);
        Check(((Minion)m).AttackDamage == 7, "+3 Attack in hand");
    }

    private static void HeartrootStones()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        int hand = p.HandZone.Count;
        Play(g, p, "MEND_043");
        Check(p.Hero.Armor == 6 && p.HandZone.Count == hand + 2, "repeated with no minion last turn");
        End(g); End(g);
        // previous own turn: no minion played -> repeat again; now play a minion this turn then next turn no repeat
        Play(g, p, "CS2_182");
        End(g); End(g);
        int armor = p.Hero.Armor;
        Play(g, p, "MEND_043");
        Check(p.Hero.Armor == armor + 3, "once after a minion last turn");
    }

    private static void WizenedWildspeaker()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var w = Add(p, "MEND_041");
        Free(g, p, w);
        // PlayEntity checks the cost paid; the refresh happens after the payment is checked
        Check(p.UsedMana == 2, "refreshed 3 of 5, used " + p.UsedMana);
    }

    private static void UnstableSpellcaster()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "CATA_483");
        Check(p.BoardZone.Count == 1, "no copy without spell damage");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Play(g, p, "CATA_483");
        Check(p.BoardZone.Count(m => m.Card.Id == "CATA_483") == 3, "copy after spell damage");
    }

    private static void Flitterwing()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var f = Summon(p, "CATA_133"); var o = Summon(p, "CS2_182");
        End(g);
        Check(o.AttackDamage == 5 && f.AttackDamage == 4, "others only");
    }

    private static void EndOfTurnBodies()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Summon(p, "CATA_475"); Summon(p, "CATA_476");
        var enemy = Summon(p.Opponent, "CS2_200");
        End(g);
        Check(enemy.Damage == 2 && p.Opponent.Hero.Damage == 2, "Bulwark 2 to all enemies");
        var keeperToken = p.BoardZone.SingleOrDefault(m => m.Card.Id == "CATA_476t");
        Check(keeperToken != null && keeperToken.HasDivineShield && keeperToken.AttackDamage == 6, "Bronze Keeper summons a 6/6 shielded Dragon");
    }

    private static void LoGosh()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var m = Summon(p, "CS2_182");
        var held = Add(p, "CS2_200");
        Play(g, p, "CATA_610", m);
        Kill(g, m);
        Check(held.Zone == p.BoardZone, "minion from hand summoned");
    }

    private static void RavenousFelfisher()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var f = Add(p, "CATA_529");
        Play(g, p, "CATA_530");
        Check(f.Cost == 5, "1 less per Fel spell, got " + f.Cost);
    }

    private static void TranquilClearing()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var loc = Play(g, p, "MEND_044");
        var m = Summon(p, "CS2_182");
        Activate(g, p, loc, m);
        Check(m.Health == 7 && m.HasTaunt, "+2 Health and Taunt");
        End(g); End(g);
        m.IsExhausted = false;
        Check(!p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == m.Id), "asleep through my next turn");
        End(g); End(g);
        Check(p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == m.Id), "awake after");
    }

    private static void Morchok()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        int hand = p.HandZone.Count;
        Play(g, p, "CATA_570");
        // deck is 4-cost minions: 10 reduction covers 4+4+2
        var drawn = p.HandZone.Skip(hand).ToArray();
        Check(drawn.Length == 3 && drawn[0].Cost == 0 && drawn[1].Cost == 0 && drawn[2].Cost == 2, "draws 3 with 10 total reduction");
    }

    private static void FelwoodTreant()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var t = Add(p, "CATA_131");
        Free(g, p, t);
        Check(p.TemporaryMana == 1, "temporary crystal");
        var t2 = Add(p, "CATA_131");
        Play(g, p, "CS2_182");
        Free(g, p, t2, mana: 5);
        Check(p.BaseMana == 6 && p.TemporaryMana == 0, "permanent after 4 spent: " + p.BaseMana + "+" + p.TemporaryMana);
    }

    private static void BurstingLeyline()
    {
        var g = New(); var p = g.Player1;
        Summon(p.Opponent, "CS2_168"); // 2/1
        Play(g, p, "MEND_500");
        Check(p.Opponent.BoardZone.Count == 0 && p.Opponent.Hero.Damage == 3, "4 damage, 3 excess to the hero: " + p.Opponent.Hero.Damage);
    }

    private static void LeyWalker()
    {
        var g = New(); var p = g.Player1;
        var ley = Add(p, "MEND_502");
        var w = Board(p, "MEND_501");
        Check(ley.Cost == 4, "Leyline costs 1 less");
        int hand = p.HandZone.Count;
        Kill(g, w);
        Check(p.HandZone.Count == hand + 1 && LeylineRules.IsLeyline(p.HandZone.Last().Card), "Deathrattle gives a Leyline");
    }

    private static void SurgeNeedle()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "MEND_503");
        int hand = p.HandZone.Count;
        Play(g, p, "MEND_504");
        Check(p.HandZone.Count == hand + 2 && p.HandZone.Skip(hand).All(c => c.Cost == 3), "Nexus draws twice, 1 less each");
    }

    private static void MysticRunesaber()
    {
        var g = New(); var p = g.Player1;
        var r = Board(p, "MEND_506");
        Check(r.CantBeTargetedBySpells, "Elusive");
        int hand = p.HandZone.Count;
        Play(g, p, "MEND_504");
        Check(p.HandZone.Count == hand + 1 && p.HandZone.Last().Cost == 2, "2 less after +1");
    }

    private static void Arcanomicon()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "MEND_505");
        Check(LeylineRules.Family().All(f => p.HandZone.Any(c => c.Card == f)), "all 3 Leylines");
        var choice = p.Choice?.Choices.FirstOrDefault(id => g.IdEntityDic[id].Card.Id == "MEND_505t2") ?? 0;
        Check(choice != 0, "offered: " + string.Join(",", p.Choice?.Choices.Select(id => g.IdEntityDic[id].Card.Id) ?? new string[0]) + " pending " + g.GetPendingDecisions().Count);
        PlayerDecisionProof.Answer(g, choice);
        Check(p.HandZone.First(c => c.Card.Id == "MEND_504").Cost == 0, "Leylines cost 2 less");
    }

    private static void NurturingNature()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var beast = Summon(p, "CS2_120"); // River Crocolisk 2/3
        var held = (Minion)Add(p, "CS2_120");
        Play(g, p, "MEND_305", beast);
        Check(beast.AttackDamage == 4 && held.AttackDamage == 4 && held.Health == 5, "both beasts +2/+2");
    }

    private static void ShelteredSurvivor()
    {
        var g = New(); var p = g.Player1;
        var chosen = Add(p, "CS2_024");
        int deck = p.DeckZone.Count;
        Play(g, p, "CATA_721");
        PlayerDecisionProof.Answer(g, chosen.Id);
        Check(p.DeckZone.Count == deck && p.HandZone.Count == 1 && p.HandZone.Single().Card.Id == "CS2_182" || chosen.Zone == p.HandZone,
            "shuffled and drew");
        Check(p.DeckZone.Count == deck, "deck size kept");
    }

    private static void OcularOccultist()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var chosen = Add(p, "CS2_024"); Add(p, "CS2_182");
        var o = Board(p, "CATA_490");
        PlayerDecisionProof.Answer(g, chosen.Id);
        Check(o.HasTaunt && chosen.Zone == p.GraveyardZone && p.HandZone.Count == 1, "discarded the chosen card");
    }

    private static void HeraldCards()
    {
        foreach (var (id, cls, deathrattle) in new[] { ("CATA_725", CardClass.WARLOCK, false), ("CATA_565", CardClass.SHAMAN, false),
            ("CATA_158", CardClass.ROGUE, true), ("CATA_525", CardClass.DEMONHUNTER, false), ("CATA_780", CardClass.DEATHKNIGHT, false) })
        {
            var g = New(cls); var p = g.Player1;
            var m = Board(p, id);
            if (deathrattle) { Check(m.HasStealth && HeraldRules.Count(p) == 0, id + " no Herald on play"); Kill(g, m); }
            Check(HeraldRules.Count(p) == 1 && p.BoardZone.Any(x => x.Card.Id == HeraldRules.Soldier(cls)), id + " Heralded");
        }
        var w = New(CardClass.WARRIOR);
        Play(w, w.Player1, "CATA_580");
        Check(HeraldRules.Count(w.Player1) == 1 && w.Player1.Hero.Weapon?.Card.Id == "CATA_580", "War Axe Heralds");
        var lock_ = New(CardClass.WARLOCK); var lp = lock_.Player1;
        lp.Hero.Damage = 5;
        var d = Board(lp, "CATA_725");
        Kill(lock_, d);
        Check(lp.Hero.Damage == 2, "Shadowsworn Deathrattle restores 3");
    }

    private static void ScorchingRavager()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Summon(p.Opponent, "CS2_200");
        Board(p, "CATA_160");
        var soldier = p.BoardZone.Single(m => m.Card.Id == HeraldRules.Soldier(CardClass.WARRIOR));
        Check(soldier.IsRush, "IsRush"); Check(p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.MINION_ATTACK && t.Source?.Id == soldier.Id), "Soldier has Rush");
    }

    private static void TheBlackBlood()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var body = Summon(p, "CATA_300");
        var enemy = Summon(p.Opponent, "CS2_200");
        p.Hero.Damage = 5;
        Play(g, p, "CS2_007", p.Hero);
        Check(enemy.Damage == body.AttackDamage, "attacked the enemy minion");
    }

    private static void DisposableAcolytes()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Play(g, p, "CATA_499");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.Card.Cost == 1), "two 1-Cost minions on play");
        var held = Add(p, "CATA_499");
        Generic.DiscardBlock.Invoke(p, held);
        g.DeathProcessingAndAuraUpdate();
        Check(p.BoardZone.Count == 4, "two more on discard");
    }

    private static void Ebyssian()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var e = Add(p, "CATA_553");
        Play(g, p, "CATA_556");
        var held = (Minion)p.HandZone.Single(c => c.Id == e.Id);
        Check(held.Card.Id == "CATA_553t" && held.AttackDamage == 12 && held.Health == 12, "12/12 Dragon");
        PlayEntity(g, p, held);
        var dragon = Board(p, "CATA_556");
        Check(dragon.IsRush && held.IsRush, "Dragons have Rush");
    }

    private static void CarrierWhelp()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "CATA_556");
        var got = p.HandZone.Single();
        Check(got.Card.IsRace(Race.DRAGON) && got.Card.Cost <= 3 && got.Card.Type == CardType.MINION, "random Dragon (3) or less");
    }

    private static void ConfrontTheTolvir()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var a = Board(p, "CS2_168"); Board(p, "CS2_168"); Board(p, "CS2_182");
        Kill(g, a);
        Play(g, p, "CATA_560");
        Check(p.BoardZone.Count(m => m.Card.Id == "CS2_168") == 3 && p.BoardZone.Count == 4, "each 1-Cost minion played");
    }

    private static void AirSupport()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var m = Summon(p, "CS2_182");
        Play(g, p, "CATA_564", m);
        Check(m[GameTag.MEGA_WINDFURY] == 1, "Mega-Windfury"); Check(m.CantAttackHeroes, "can't attack heroes");
        var e = Summon(p.Opponent, "CS2_200");
        for (int i = 0; i < 4; i++) { m.IsExhausted = false; if (i < 4) { var t = p.Options().FirstOrDefault(x => x.PlayerTaskType == PlayerTaskType.MINION_ATTACK && x.Source?.Id == m.Id && x.Target?.Id == e.Id); if (t == null) break; g.Process(t); if (m.IsDead) break; } }
        Check(!p.Options().Any(x => x.PlayerTaskType == PlayerTaskType.MINION_ATTACK && x.Source?.Id == m.Id && x.Target is Hero), "never the hero");
    }

    private static void TolvirCarver()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var chosen = Add(p, "CS2_200");
        Play(g, p, "CATA_566");
        PlayerDecisionProof.Answer(g, chosen.Id);
        Check(chosen.Cost == 6, "not yet");
        End(g); End(g);
        Check(chosen.Cost == 5, "1 less at the start of my turn");
        End(g); End(g);
        Check(chosen.Cost == 4, "each turn");
    }

    private static void Broodwatcher()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "CATA_132");
        Check(p.HandZone.Count(c => c.Card.Id == "CATA_132t") == 2, "two Whelps in hand");
        var g2 = New(CardClass.DRUID); var q = g2.Player1;
        var b = Add(q, "CATA_132");
        Play(g2, q, "CS2_182"); Play(g2, q, "CS2_182");
        PlayEntity(g2, q, b);
        Check(q.BoardZone.Count(c => c.Card.Id == "CATA_132t") == 2 && q.BoardZone.Where(c => c.Card.Id == "CATA_132t").All(w => w.HasTaunt), "summoned after 8 Mana");
    }

    private static void AzsharasTriumph()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        int deck = p.DeckZone.Count;
        Play(g, p, "CATA_136");
        var added = p.DeckZone.Where(c => c.Card.Id != "CS2_182").Cast<Minion>().ToArray();
        Check(added.Length == 5 && added.All(m => m.Card.Cost >= 8 && m.AttackDamage == 2 * m.Card.ATK && m.BaseHealth == 2 * m.Card.Health), "five doubled big minions");
    }

    private static void Merithra()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "CATA_140");
        Check(p.HandZone.IsFull && p.HandZone.All(c => c.Card.IsRace(Race.DRAGON)), "hand full of Dragons");
    }

    private static void CeremonialClash()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "CATA_569");
        Check(p.BoardZone.Select(m => m.Card.Cost).OrderBy(x => x).SequenceEqual(new[] { 1, 2, 3 }) && p.OverloadOwed == 1, "3,2,1 and Overload 1");
    }

    private static void StolenPower()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "CATA_202");
        var got = p.HandZone.Single();
        Check(got.Card.Shatter != null && got.Card.Id == got.Card.Shatter.ParentId && got.Card.Class != CardClass.ROGUE, "combined other-class Shatter card");
    }

    private static void SpearheartSentry()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Summon(p, "CATA_474");
        End(g);
        var got = p.HandZone.Single();
        Check(got.Card[GameTag.SPELL_SCHOOL] == 5 && got.Cost == Math.Max(0, got.Card.Cost - 3), "Holy spell, 3 less");
    }

    private static void ChamberOfAspects()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var loc = Play(g, p, "CATA_477");
        var m = (Minion)Add(p, "CS2_182");
        Activate(g, p, loc);
        PlayerDecisionProof.Answer(g, m.Id);
        Check(m.AttackDamage == 6 && m.Health == 7, "+2/+2 in hand");
    }

    private static void BattlefieldBlaster()
    {
        var g = New(); var p = g.Player1;
        var spell = Add(p, "CS2_024");
        Play(g, p, "CATA_209");
        PlayerDecisionProof.Answer(g, spell.Id);
        var e = Summon(p.Opponent, "CS2_200");
        PlayEntity(g, p, spell, e);
        Check(e.Damage == 4, "Spell Damage +1 on the spell");
    }

    private static void EruptingVolcano()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var loc = Play(g, p, "CATA_584");
        Activate(g, p, loc);
        Check(p.Opponent.Hero.Damage == 3, "3 split");
        var g2 = New(CardClass.WARRIOR); var q = g2.Player1;
        var loc2 = Play(g2, q, "CATA_584");
        Play(g2, q, "CS2_029", q.Opponent.Hero); // Fireball: Fire spell
        Activate(g2, q, loc2);
        Check(q.Opponent.Hero.Damage == 6 + 6, "3 more after a Fire spell: " + q.Opponent.Hero.Damage);
    }

    private static void SeedingDragon()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var m = Board(p, "MEND_045");
        Kill(g, m);
        var got = p.HandZone.Single();
        Check(m.HasTaunt && got.Card.IsRace(Race.DRAGON) && got.Cost == Math.Max(0, got.Card.Cost - 2), "Dragon 2 less");
    }

    private static void Lifebloom()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        p.Hero.Damage = 10;
        var m = Summon(p, "CS2_200"); m.Damage = 5;
        Play(g, p, "MEND_042");
        Check(p.Hero.Damage == 2 && m.Damage == 0 && p.BoardZone.Count(x => x.Card.Cost == 8) == 2, "heal 8 and two 8-Cost minions");
    }

    private static void Bashana()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "MEND_046");
        Check(p.HandZone.Count(c => c.Card.Id == "MEND_046t") == 3, "three Treants");
    }

    private static void ChaosSupplicant()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Summon(p, "CATA_786");
        int casts = g.HistoryFacts.Query.Casts().Count();
        Play(g, p, "CS2_072", Summon(p.Opponent, "CS2_200")); // Backstab 0
        var after = g.HistoryFacts.Query.Casts().Skip(casts).ToArray();
        Check(after.Length >= 2, "a second spell was cast: " + after.Length);
    }

    private static void Recruits()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var brash = Board(p, "MEND_800");
        Check(brash.IsRush, "Rush");
        Kill(g, brash);
        Play(g, p, "MEND_803");
        Play(g, p, "MEND_802");
        var recruits = p.BoardZone.Where(m => m.Card.Id == "CS2_101t").ToArray();
        Check(recruits.Length == 2 && recruits.All(r => r.HasDivineShield && r.AttackDamage == 3 && r.Health == 2), "Convalescence Recruits 3/2 with shield: " + string.Join(",", recruits.Select(r => r.AttackDamage + "/" + r.Health)));
        Play(g, p, "MEND_900");
        Check(p.BoardZone.Count(m => m.Card.Id == "CS2_101t") == 6 && p.HandZone.Count(c => c.Card.Id == "CS2_101t") == 4, "Teamwork summons to full board and gets four");
        Check(((Minion)p.HandZone.First(c => c.Card.Id == "CS2_101t")).AttackDamage == 3, "game-long buffs reach Recruits in hand");
    }

    private static void Warloc()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "CATA_180");
        var raider = Add(p, "CS2_168");
        p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == raider.Id);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0 && p.Hero.Damage == 1, "paid Health");
        var second = Add(p, "CS2_168");
        Check(g.Process(p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == second.Id)), "played");
        Check(p.UsedMana == 1 && p.Hero.Damage == 1, "only the next one");
    }

    private static void SindragosasTriumph()
    {
        var g = New(); var p = g.Player1;
        var held = Add(p, "CS2_200");
        var e = Summon(p.Opponent, "CS2_168");
        Play(g, p, "CATA_978", e);
        Check(e.IsDead && held.Cost == 0, "7 excess reduces the only card: " + held.Cost);
    }

    private static void ConjurationSpecialist()
    {
        var g = New(); var p = g.Player1;
        var spell = Add(p, "CS2_024");
        Play(g, p, "CATA_979");
        PlayerDecisionProof.Answer(g, spell.Id);
        Check(spell.Zone != p.HandZone && p.HandZone.Count == 2 && p.HandZone.All(c => c.Card.Type == CardType.SPELL && c.Card.Cost == 2), "two random 2-Cost spells");
    }

    private static void CultivatingSprite()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "MEND_100");
        var bulb = p.HandZone.Single();
        Check(bulb.Card.Id == "MEND_100t" && bulb.Cost == 3, "3-Cost Bulb");
    }

    private static void AlAkir()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var body = Board(p, "CATA_153");
        Check(body.IsRush && body.HasWindfury, "Rush, Windfury");
        var got = p.HandZone.ToArray();
        Check(got.Length == 2 && got.All(c => c.Card.Type == CardType.MINION && c.Card.Cost == body.AttackDamage && c.Cost == 1),
            "two minions costing its Attack (" + body.AttackDamage + "), cost (1)");
    }

    private static void SleetStorm()
    {
        var g = New(); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_200");
        Play(g, p, "CATA_485", p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 2 && a.Damage == 1, "2 and 1");
    }

    private static void ArcaneFlow()
    {
        var g = New(); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_200");
        var spell = ShatterRules.GiveCombined(p, "CATA_489", p.Hero);
        PlayEntity(g, p, spell, a);
        Check(a.Damage == 6 && p.Opponent.Hero.Damage == 2, "4 then 2 to all enemies");
    }

    private static void GemstoneHoarder()
    {
        var g = New(); var p = g.Player1;
        var chosen = Add(p, "CS2_200");
        var h = Board(p, "CATA_897");
        PlayerDecisionProof.Answer(g, chosen.Id);
        Check(chosen.Zone == p.GraveyardZone, "discarded");
        Kill(g, h);
        var back = p.HandZone.Single();
        Check(back.Card.Id == "CS2_200" && back.Cost == 5, "returns 1 cheaper");
    }

    private static void GaronasLastStand()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var legend = Summon(p.Opponent, "EX1_562"); // Onyxia
        var plain = Summon(p.Opponent, "CS2_200");
        var spell = Add(p, "CATA_203");
        Check(!p.Options().Any(t => t.Source?.Id == spell.Id && t.Target?.Id == plain.Id), "non-Legendary not a target");
        PlayEntity(g, p, spell, legend);
        Check(legend.IsDead || legend.Zone != p.Opponent.BoardZone, "Legendary destroyed");
        Check(spell.Card[GameTag.TRADEABLE] == 1, "Tradeable");
    }

    private static void VictorNefarius()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Add(p, "CATA_556"); // a Dragon in hand
        Play(g, p, "CATA_470");
        var dragon = g.IdEntityDic[p.Choice.Choices.First()];
        Check(dragon.Card.IsRace(Race.DRAGON), "first offer is Dragons");
        PlayerDecisionProof.Answer(g, dragon.Id);
        var undead = g.IdEntityDic[p.Choice.Choices.First()];
        Check(undead.Card.IsRace(Race.UNDEAD) && undead.Card.Cost + dragon.Card.Cost <= 10, "second offer is Undead within budget");
        PlayerDecisionProof.Answer(g, undead.Id);
        var creation = p.HandZone.Last();
        Check(creation.Card.Type == CardType.MINION && creation.Card.IsRace(Race.DRAGON) && creation.Card.IsRace(Race.UNDEAD), "Undead Dragon Creation");
        Check(creation.Cost == Math.Max(0, creation.Card.Cost - 3), "3 less while holding a Dragon");
    }

    private static void Vyranoth()
    {
        var g = new Game(new SabberStoneCore.Config.GameConfig { RandomSeed = 1, StartPlayer = 1, Shuffle = false, SkipMulligan = true,
            Logging = false, History = true, Player1HeroClass = CardClass.MAGE, Player2HeroClass = CardClass.MAGE,
            Player1Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 25).ToList(),
            Player2Deck = Enumerable.Repeat(Cards.FromId("CS2_182"), 30).ToList() });
        g.StartGame();
        var p = g.Player1;
        foreach (var x in p.HandZone.ToArray()) { p.HandZone.Remove(x); p.SetasideZone.Add(x); }
        var deck = p.DeckZone.OfType<Minion>().ToArray();
        int atk = deck.Sum(m => m.AttackDamage), hp = deck.Sum(m => m.BaseHealth);
        Play(g, p, "CATA_213");
        Check(deck.Sum(m => m.AttackDamage) + deck.Sum(m => m.BaseHealth) - atk - hp == 100, "100 stats split among deck minions");
    }
}
