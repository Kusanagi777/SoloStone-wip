using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks.PlayerTasks;
using static Core2026Proof;

/// <summary>Across the Timeways (TIME_TRAVEL: TIME_ cards and the END_ mini-set) parity scenarios against the retail
/// 37.2.2 text. Each scenario runs the card through the real play path and checks the printed effect; the per-card
/// proofs under Sets/TIME_TRAVEL cover presentation and edge cases. Results per card: docs/parity/sets/TIME.tsv.</summary>
internal static class ParityTIMEProof
{
    private static readonly List<string> Failures = new();
    private static int passed;
    private static void Check(bool condition, string message) => Core2026Proof.Check(condition, "ParityTIME: " + message);

    internal static void Run()
    {
        Failures.Clear(); passed = 0;
        foreach (var (name, scenario) in Scenarios())
        {
            try { scenario(); passed++; }
            catch (Exception e) { Failures.Add(name + ": " + e.Message); }
        }
        foreach (var failure in Failures) Console.WriteLine("FAIL ParityTIME " + failure);
        if (Failures.Count > 0) throw new Exception($"ParityTIME: {Failures.Count} scenario(s) failed");
        Console.WriteLine($"PASS ParityTIME: {passed} scenarios");
    }

    private static Game New(CardClass cls = CardClass.MAGE) => HeraldProof.New(cls);

    private static IPlayable ToDeck(Controller p, string id)
    {
        var e = Entity.FromCard(p, Cards.FromId(id));
        e.Zone?.Remove(e);
        p.DeckZone.Add(e);
        return e;
    }

    private static void EmptyDeck(Controller p)
    {
        foreach (var e in p.DeckZone.ToArray()) { p.DeckZone.Remove(e); p.SetasideZone.Add(e); }
    }

    private static void ChooseOne(Game g, Controller p, IPlayable source, int option)
    {
        p.BaseMana = 10; p.UsedMana = 0; p.TemporaryMana = 0;
        var task = p.Options().OfType<PlayCardTask>().FirstOrDefault(t => t.Source?.Id == source.Id && t.ChooseOne == option);
        Check(task != null && g.Process(task), "choose one play accepted: " + source.Card.Id + " option " + option);
    }

    private static bool CanTarget(Controller p, IPlayable source, ICharacter target) =>
        p.Options().Any(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == source.Id && t.Target?.Id == target.Id);

    private static void HeroPower(Game g, Controller p, ICharacter target)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_POWER && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "hero power accepted");
    }

    private static IEnumerable<(string, Action)> Scenarios()
    {
        yield return ("TIME_032 Chronogor splits your deck's extremes", Chronogor);
        yield return ("TIME_858 Temporal Construct draws the excess", TemporalConstruct);
        yield return ("TIME_031 RAFAAM LADDER!! draws three different Costs", RafaamLadder);
        yield return ("TIME_855 Arcane Barrage hits the target and two others", ArcaneBarrage);
        yield return ("TIME_611 Timestop damages and freezes two enemies", Timestop);
        yield return ("TIME_871 Heir of Hereafter counts damaged minions on both sides", HeirOfHereafter);
        yield return ("TIME_429 Divine Augur sets hand minions to the higher stat", DivineAugur);
        yield return ("TIME_715 For Glory! costs less per enemy minion", ForGlory);
        yield return ("TIME_852 Azure Queen Sindragosa needs another Dragon", Sindragosa);
        yield return ("END_004 Remnant of Rage costs less per death this turn", RemnantOfRage);
        yield return ("END_028 For All Time and END_030 Haywire Hornswog", ForAllTimeAndHornswog);
        yield return ("TIME_054 Time Skipper gives each player a Coin at their turn end", TimeSkipper);
        yield return ("TIME_050 Sentient Hourglass swaps after surviving", SentientHourglass);
        yield return ("TIME_060 Quantum Destabilizer takes double damage", QuantumDestabilizer);
        yield return ("TIME_214 Flux Revenant grows from a friendly Nature spell", FluxRevenant);
        yield return ("TIME_705 Krona sets the bottom five to (1)", Krona);
        yield return ("TIME_023 Contingency draws the bottom two", Contingency);
        yield return ("TIME_061 Timeless Causality reverses the deck", TimelessCausality);
        yield return ("TIME_714 Chrono-Lord Epoch destroys last turn's plays", ChronoLordEpoch);
        yield return ("TIME_703 Endangered Dodo at 10 Health", EndangeredDodo);
        yield return ("END_010 Twilight Timereaver sets Attack of others to 1", TwilightTimereaver);
        yield return ("END_025 Eternal Firebolt returns after a kill", EternalFirebolt);
        yield return ("END_020 Eternal Toil draws or summons", EternalToil);
        yield return ("TIME_216 Nascent Bolt draws two if it survives", NascentBolt);
        yield return ("END_014 Synchronized Spark buffs on a kill", SynchronizedSpark);
        yield return ("END_023 Bitter End freezes three, destroys the damaged", BitterEnd);
        yield return ("END_034 Crumblecrusher destroys a minion and the weapon", Crumblecrusher);
        yield return ("TIME_890 Medivh silences then destroys all other minions", Medivh);
        yield return ("TIME_435 Eternus targets only low-Health enemies", Eternus);
        yield return ("TIME_427 Cleansing Lightspawn deals its Health with Lifesteal", CleansingLightspawn);
        yield return ("TIME_875 Garona rounds the subtraction up", Garona);
        yield return ("TIME_603 Ticking Timebomb destroys an enemy minion", TickingTimebomb);
        yield return ("TIME_064 Chrono-Lord Deios doubles end of turn effects", Deios);
        yield return ("TIME_617 Chronochiller stops the turn draw", Chronochiller);
        yield return ("TIME_100 Hourglass Attendant buffs hand minions", HourglassAttendant);
        yield return ("TIME_872 Undefeated Champion fills the enemy board", UndefeatedChampion);
        yield return ("TIME_873 Unleash the Crocolisks", UnleashTheCrocolisks);
        yield return ("TIME_443 Hounds of Fury attack the lowest Health enemy", HoundsOfFury);
        yield return ("TIME_449 Lasting Legacy", LastingLegacy);
        yield return ("END_002 Wicked Blightspawn equips, then buffs", WickedBlightspawn);
        yield return ("END_008 Enduring Roach refreshes 2 Mana", EnduringRoach);
        yield return ("TIME_716 Slow Motion taxes only the next enemy turn", SlowMotion);
        yield return ("TIME_047 Devious Coyote counts enemy hero damage", DeviousCoyote);
        yield return ("END_019 Endtime Survivor after hero damage", EndtimeSurvivor);
        yield return ("TIME_614 Liferender needs a Health change", Liferender);
        yield return ("TIME_600 Precise Shot in the center", PreciseShot);
        yield return ("END_021 Dimensional Weaponsmith buffs hand minions and weapons", DimensionalWeaponsmith);
        yield return ("END_035 Omen of the End destroys five enemy deck cards", OmenOfTheEnd);
        yield return ("END_006 Chronikar gives Attack for three turns", Chronikar);
        yield return ("TIME_015 Hardlight Protector shields the hero", HardlightProtector);
        yield return ("TIME_434 Temporal Traveler's Shadow attacks", TemporalTraveler);
        yield return ("TIME_043 PMM Infinitizer sets 8/8", PMMInfinitizer);
        yield return ("TIME_019 Manifested Timeways needs an Aura", ManifestedTimeways);
        yield return ("TIME_612 Blood Draw costs Health and Discovers a spell", BloodDraw);
        yield return ("TIME_102 Circadiamancer discounts at the start of your turns", Circadiamancer);
        yield return ("TIME_613 Cryofrozen Champion gets a cheaper Legendary", CryofrozenChampion);
        yield return ("TIME_000 Semi-Stable Portal discounts by 3", SemiStablePortal);
        yield return ("TIME_018 Mend the Timeline heals by the Costs", MendTheTimeline);
        yield return ("TIME_034 Stadium Announcer arms both heroes", StadiumAnnouncer);
        yield return ("TIME_008 Bygone Doomspeaker discards from both hands", BygoneDoomspeaker);
        yield return ("TIME_001 Chrono Daggers throws three knives", ChronoDaggers);
        yield return ("TIME_441 Aeon Rend hits two different enemies", AeonRend);
        yield return ("TIME_433 Cease to Exist silences and destroys", CeaseToExist);
        yield return ("TIME_003 Portal Vanguard draws and buffs a minion", PortalVanguard);
        yield return ("TIME_014 Instant Multiverse summons 12 Mana worth", InstantMultiverse);
        yield return ("TIME_025 Twilight Timehopper and Shred of Time cast when drawn", ShredOfTime);
        yield return ("TIME_027 Tachyon Barrage splits 6 among enemies", TachyonBarrage);
        yield return ("TIME_028 Fatebreaker and TIME_029 Ruinous Velocidrake cast a Shred", ShredCasters);
        yield return ("TIME_051 Soldier of the Infinite doubles its Attack", SoldierOfTheInfinite);
        yield return ("TIME_048 Clockwork Rager counts your turns", ClockworkRager);
        yield return ("TIME_006 Mirror Dimension and TIME_062 Chronicle Keeper read a held Dragon", HeldDragon);
        yield return ("END_033 Prescient Slitherdrake and TIME_022 Perennial Serpent discounts", Discounts);
        yield return ("END_022 Time-Twisted Seer and TIME_856 Algeth'ar Instructor Spell Damage", SpellDamage);
        yield return ("END_026 Fragment of Nothing draws after a spell on a minion", FragmentOfNothing);
        yield return ("TIME_213 Primordial Overseer after a held Nature spell", PrimordialOverseer);
        yield return ("TIME_217 Stormrook summons instead of taking Nature damage", Stormrook);
        yield return ("TIME_021 Doomsday Prepper Outcast", DoomsdayPrepper);
        yield return ("TIME_711 Flashback Combo gives +1 Attack", Flashback);
        yield return ("TIME_712 Dethrone Combo summons an 8-Cost", Dethrone);
        yield return ("TIME_710 Troubled Double Combo copies", TroubledDouble);
        yield return ("TIME_605 Epoch Stalker and TIME_059 Living Paradox", Copies);
        yield return ("TIME_702 Ebb and Flow after a minion played", EbbAndFlow);
        yield return ("TIME_042 King Maluk discards the hand", KingMaluk);
        yield return ("TIME_750 Precursory Strike draws a minion", PrecursoryStrike);
        yield return ("TIME_447 Power Word: Barrier and TIME_037 Disciple of the Dove", HandHealth);
        yield return ("TIME_431 Amber Priestess heals by its Health", AmberPriestess);
        yield return ("TIME_616 Memoriam Manifest resummons the highest Cost Undead", MemoriamManifest);
        yield return ("END_009 Splintered Reality counts dead Treants", SplinteredReality);
        yield return ("END_032 Winged Aberration Combo", WingedAberration);
        yield return ("END_016 Chronoclaws discards the highest Cost", Chronoclaws);
        yield return ("TIME_870 Gladiatorial Combat", GladiatorialCombat);
        yield return ("TIME_046 Cyborg Patriarch is Dormant for 3 turns", CyborgPatriarch);
        yield return ("TIME_058 Paltry Flutterwing summons a Dormant 2-Cost", PaltryFlutterwing);
        yield return ("TIME_049 Dangerous Variant transforms at your turn start", DangerousVariant);
        yield return ("TIME_055 Unknown Voyager transforms after surviving damage", UnknownVoyager);
        yield return ("END_011 Acceleration Aura gives a temporary crystal", AccelerationAura);
        yield return ("TIME_700 Chronological Aura summons a 3/5 Taunt Dragon", ChronologicalAura);
        yield return ("TIME_810 Past Silvermoon deals 5 to a random enemy minion", PastSilvermoon);
        yield return ("END_024 Flames of Infinity kills the highest Health minion", FlamesOfInfinity);
        yield return ("TIME_620 Untimely Death resummons", UntimelyDeath);
        yield return ("END_037 Endtime Murozond fills, heals and skips your next turn", EndtimeMurozond);
        yield return ("TIME_615 Forgotten Millennium fills the hand with Health-cost Undead", ForgottenMillennium);
    }

    private static void Chronogor()
    {
        var g = New(); var p = g.Player1;
        var high1 = ToDeck(p, "CS2_186"); var high2 = ToDeck(p, "CS2_200");
        var low1 = ToDeck(p, "CS2_168"); var low2 = ToDeck(p, "CS2_120");
        int theirDeck = p.Opponent.DeckZone.Count;
        Play(g, p, "TIME_032");
        Check(high1.Zone == p.HandZone && high2.Zone == p.HandZone, "you draw your two highest");
        Check(low1.Zone == p.Opponent.HandZone && low2.Zone == p.Opponent.HandZone && low1.Controller == p.Opponent, "opponent draws your two lowest");
        Check(p.Opponent.DeckZone.Count == theirDeck, "opponent's own deck untouched");
    }

    private static void TemporalConstruct()
    {
        var g = New(); var p = g.Player1;
        var raider = Summon(p.Opponent, "CS2_168"); // 2/1: 4 excess
        int hand = p.HandZone.Count;
        Play(g, p, "TIME_858", raider);
        Check(raider.IsDead || raider.Zone != p.Opponent.BoardZone, "target dies");
        Check(p.HandZone.Count == hand + 4, "drew 4 (excess), hand " + p.HandZone.Count);
    }

    private static void RafaamLadder()
    {
        var g = New(); var p = g.Player1;
        ToDeck(p, "CS2_168"); ToDeck(p, "CS2_120");
        Play(g, p, "TIME_031");
        var costs = p.HandZone.Select(c => c.Cost).ToArray();
        Check(costs.Length == 3 && costs.Distinct().Count() == 3, "three different Costs: " + string.Join(",", costs));
    }

    private static void ArcaneBarrage()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        var target = Summon(o, "CS2_186"); var a = Summon(o, "CS2_186"); var b = Summon(o, "CS2_186");
        var mine = Summon(p, "CS2_186");
        Play(g, p, "TIME_855", target);
        int others = new[] { a, b }.Count(m => m.Damage == 2) + (o.Hero.Damage == 2 ? 1 : 0);
        Check(target.Damage == 3, "target took 3");
        Check(others == 2 && a.Damage + b.Damage + o.Hero.Damage == 4, "two other enemies took 2");
        Check(mine.Damage == 0 && p.Hero.Damage == 0, "friendly side untouched");
    }

    private static void Timestop()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1; var o = p.Opponent;
        var a = Summon(o, "CS2_186"); var b = Summon(o, "CS2_186"); var mine = Summon(p, "CS2_186");
        Play(g, p, "TIME_611", o.Hero);
        Check(o.Hero.Damage == 3, "3 damage");
        Check(a.IsFrozen && b.IsFrozen && !mine.IsFrozen, "both enemy minions frozen");
    }

    private static void HeirOfHereafter()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var m = Summon(p, "CS2_186"); m.Damage = 1;
        var e1 = Summon(p.Opponent, "CS2_186"); e1.Damage = 1;
        var e2 = Summon(p.Opponent, "CS2_186"); e2.Damage = 2;
        Summon(p.Opponent, "CS2_186");
        var heir = (Minion)Play(g, p, "TIME_871");
        Check(heir.AttackDamage == 2 + 6 && heir.Health == 6 + 6 && heir.HasTaunt, "+2/+2 per damaged minion (3): " + heir.AttackDamage + "/" + heir.Health);
    }

    private static void DivineAugur()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var yeti = (Minion)Add(p, "CS2_182");    // 4/5
        var raider = (Minion)Add(p, "CS2_168");  // 2/1
        Play(g, p, "TIME_429");
        Check(yeti.AttackDamage == 5 && yeti.Health == 5, "4/5 becomes 5/5");
        Check(raider.AttackDamage == 2 && raider.Health == 2, "2/1 becomes 2/2");
    }

    private static void ForGlory()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var spell = Add(p, "TIME_715");
        Summon(p.Opponent, "CS2_182"); Summon(p.Opponent, "CS2_182"); Summon(p, "CS2_182");
        g.AuraUpdate();
        Check(spell.Cost == 3, "5 - 2 enemy minions = 3, got " + spell.Cost);
        int hand = p.HandZone.Count;
        PlayEntity(g, p, spell);
        Check(p.HandZone.Count == hand - 1 + 2, "drew 2");
    }

    private static void Sindragosa()
    {
        var g = New(); var p = g.Player1;
        var intellect = Add(p, "CS2_023"); // Arcane Intellect, 3, Arcane
        var fireball = Add(p, "CS2_029");
        Summon(p, "TIME_852"); g.AuraUpdate();
        Check(intellect.Cost == 3, "Sindragosa alone is not another Dragon: " + intellect.Cost);
        Summon(p, "NEW1_023"); g.AuraUpdate(); // Faerie Dragon
        Check(intellect.Cost == 1 && fireball.Cost == 4, "Arcane spell 2 less with another Dragon, Fire untouched");
    }

    private static void RemnantOfRage()
    {
        var g = New(); var p = g.Player1;
        var remnant = Add(p, "END_004");
        Kill(g, Summon(p, "CS2_168")); Kill(g, Summon(p.Opponent, "CS2_168"));
        g.AuraUpdate();
        Check(remnant.Cost == 5, "7 - 2 deaths = 5, got " + remnant.Cost);
        int hand = p.HandZone.Count;
        PlayEntity(g, p, remnant);
        Check(p.HandZone.Count == hand - 1 + 2, "Battlecry draws 2");
        End(g); End(g);
        Check(remnant.Zone != p.HandZone, "played");
        var next = Add(p, "END_004"); g.AuraUpdate();
        Check(next.Cost == 7, "count resets next turn");
    }

    private static void ForAllTimeAndHornswog()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var small = Summon(p, "CS2_182"); var big = Summon(p.Opponent, "CS2_186"); var enemySmall = Summon(p.Opponent, "CS2_168");
        var swog = Add(p, "END_030");
        Play(g, p, "END_028");
        Check(small.Zone != p.BoardZone && enemySmall.Zone != p.Opponent.BoardZone && big.Zone == p.Opponent.BoardZone, "destroys 4-or-less Attack on both sides");
        Check(p.OverloadOwed == 2, "Overload (2)");
        g.AuraUpdate();
        Check(swog.Cost == 4, "Hornswog costs 6 - 2 overloaded, got " + swog.Cost);
    }

    private static void TimeSkipper()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        Summon(p, "TIME_054");
        End(g);
        Check(p.HandZone.Count(c => c.Card.Id == "GAME_005") == 1 && o.HandZone.All(c => c.Card.Id != "GAME_005"), "you get a Coin at your turn end");
        End(g);
        Check(o.HandZone.Count(c => c.Card.Id == "GAME_005") == 1 && p.HandZone.Count(c => c.Card.Id == "GAME_005") == 1, "opponent gets a Coin at their turn end");
    }

    private static void SentientHourglass()
    {
        var g = New(); var p = g.Player1;
        var glass = Summon(p, "TIME_050"); // 4/9
        Play(g, p, "CS2_024", glass); // Frostbolt 3 -> 4/6
        Check(glass.AttackDamage == 6 && glass.Health == 4, "swapped to 6/4, got " + glass.AttackDamage + "/" + glass.Health);
    }

    private static void QuantumDestabilizer()
    {
        var g = New(); var p = g.Player1;
        var q = Summon(p, "TIME_060"); // 4/9
        Play(g, p, "CS2_024", q);
        Check(q.Damage == 6, "3 becomes 6, got " + q.Damage);
    }

    private static void FluxRevenant()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var rev = Summon(p, "TIME_214"); // 1/4
        var enemy = Summon(p.Opponent, "CS2_186");
        Play(g, p, "TIME_212", rev); // Lightning Rod: Nature, 2 to friendly, 4 to random enemy minion
        Check(rev.Damage == 0 && rev.AttackDamage == 3 && rev.Health == 5, "+2/+1 instead of damage, got " + rev.AttackDamage + "/" + rev.Health);
        Check(enemy.Damage == 4, "rest of the spell still resolves");
        Play(g, p, "CS2_024", rev); // Frostbolt is Frost
        Check(rev.Damage == 3, "non-Nature spell damages normally");
    }

    private static void Krona()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var deck = p.DeckZone.ToArray();
        Play(g, p, "TIME_705");
        Check(deck.Take(5).All(c => c.Cost == 1) && deck.Skip(5).All(c => c.Cost == 4), "bottom 5 cost 1, rest unchanged");
    }

    private static void Contingency()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var bottom = p.DeckZone.Take(2).ToArray();
        Play(g, p, "TIME_023");
        Check(bottom.All(c => c.Zone == p.HandZone) && p.HandZone.Count == 2, "drew the bottom two");
    }

    private static void TimelessCausality()
    {
        var g = New(); var p = g.Player1;
        var before = p.DeckZone.Select(c => c.Id).ToArray();
        Play(g, p, "TIME_061");
        Check(p.DeckZone.Select(c => c.Id).SequenceEqual(before.Reverse()), "deck order reversed");
    }

    private static void ChronoLordEpoch()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1; var o = p.Opponent;
        var old = Summon(o, "CS2_182");
        End(g);
        var played = (Minion)Play(g, o, "CS2_120");
        var summoned = Summon(o, "CS2_168");
        End(g);
        Play(g, p, "TIME_714");
        Check(played.Zone != o.BoardZone, "minion played last turn destroyed");
        Check(old.Zone == o.BoardZone && summoned.Zone == o.BoardZone, "earlier and merely summoned minions survive");
    }

    private static void EndangeredDodo()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        p.Hero.Damage = 20;
        Play(g, p, "TIME_703");
        var dodos = p.BoardZone.Where(m => m.Card.Id == "TIME_703").ToArray();
        Check(dodos.Length == 2 && dodos.All(d => d.AttackDamage == 10 && d.Health == 10 && d.HasTaunt), "10/10 and a 10/10 copy");
        var g2 = New(CardClass.DRUID); var p2 = g2.Player1; p2.Hero.Damage = 19;
        Play(g2, p2, "TIME_703");
        Check(p2.BoardZone.Count == 1 && p2.BoardZone[0].AttackDamage == 5, "11 Health: no effect");
    }

    private static void TwilightTimereaver()
    {
        var g = New(); var p = g.Player1;
        var mine = Summon(p, "CS2_186"); var theirs = Summon(p.Opponent, "CS2_186");
        var reaver = Add(p, "END_010");
        ChooseOne(g, p, reaver, 1);
        Check(mine.AttackDamage == 1 && theirs.AttackDamage == 1 && ((Minion)reaver).AttackDamage == 5, "Attack of all other minions set to 1");
        var g2 = New(); var p2 = g2.Player1;
        var m2 = Summon(p2.Opponent, "CS2_186"); var r2 = Add(p2, "END_010");
        ChooseOne(g2, p2, r2, 2);
        Check(m2.Health == 1 && m2.AttackDamage == 7 && ((Minion)r2).Health == 5, "Health of all other minions set to 1");
    }

    private static void EternalFirebolt()
    {
        var g = New(); var p = g.Player1;
        p.Hero.Damage = 5;
        var raider = Summon(p.Opponent, "CS2_168");
        var bolt = Play(g, p, "END_025", raider);
        Check(p.Hero.Damage == 2, "Lifesteal healed 3");
        Check(bolt.Zone != p.HandZone, "not back before the turn ends");
        End(g);
        Check(bolt.Zone == p.HandZone, "returned to hand at the end of your turn");
        End(g);
        var golem = Summon(p.Opponent, "CS2_186");
        PlayEntity(g, p, bolt, golem);
        End(g);
        Check(bolt.Zone != p.HandZone, "no return without a kill");
    }

    private static void EternalToil()
    {
        var g = New(); var p = g.Player1;
        var golem = Summon(p.Opponent, "CS2_186");
        int hand = p.HandZone.Count;
        Play(g, p, "END_020", golem);
        Check(p.HandZone.Count == hand + 1 && golem.Damage == 1, "survivor: draw a card");
        var raider = Summon(p.Opponent, "CS2_168");
        Play(g, p, "END_020", raider);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 1, "kill: summon a random 1-Cost minion");
    }

    private static void NascentBolt()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var golem = Summon(p.Opponent, "CS2_186");
        int hand = p.HandZone.Count;
        Play(g, p, "TIME_216", golem);
        Check(golem.Damage == 5 && p.HandZone.Count == hand + 2, "survived: drew 2");
        var yeti = Summon(p.Opponent, "CS2_182");
        hand = p.HandZone.Count;
        Play(g, p, "TIME_216", yeti);
        Check(p.HandZone.Count == hand, "killed: no draw");
    }

    private static void SynchronizedSpark()
    {
        var g = New(); var p = g.Player1;
        var mine = Summon(p, "CS2_182");
        var raider = Summon(p.Opponent, "CS2_168");
        Play(g, p, "END_014", raider);
        Check(mine.AttackDamage == 7 && mine.Health == 8, "friendly minion +3/+3");
        var golem = Summon(p.Opponent, "CS2_186");
        Play(g, p, "END_014", golem);
        Check(mine.AttackDamage == 7, "no buff when it survives");
    }

    private static void BitterEnd()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        var left = Summon(o, "CS2_186"); var mid = Summon(o, "CS2_186"); var right = Summon(o, "CS2_186"); var far = Summon(o, "CS2_186");
        left.Damage = 1;
        Play(g, p, "END_023", mid);
        Check(left.Zone != o.BoardZone, "damaged neighbor destroyed");
        Check(mid.IsFrozen && right.IsFrozen && !far.IsFrozen && mid.Zone == o.BoardZone, "undamaged ones frozen, not destroyed");
    }

    private static void Crumblecrusher()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        var m = Summon(o, "CS2_182");
        End(g); Play(g, o, "CS2_106"); End(g);
        Check(o.Hero.Weapon != null, "enemy has a weapon");
        Play(g, p, "END_034");
        Check(m.Zone != o.BoardZone && o.Hero.Weapon == null, "minion and weapon destroyed");
    }

    private static void Medivh()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1; var o = p.Opponent;
        Summon(o, "EX1_096"); Summon(p, "EX1_096"); Summon(o, "CS2_186");
        int hand = o.HandZone.Count, mine = p.HandZone.Count;
        var medivh = Play(g, p, "TIME_890");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0] == medivh && o.BoardZone.Count == 0, "all other minions destroyed");
        Check(o.HandZone.Count == hand && p.HandZone.Count == mine, "silenced first: no Deathrattle draws");
    }

    private static void Eternus()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1; var o = p.Opponent;
        var small = Summon(o, "CS2_168"); var big = Summon(o, "CS2_182");
        var eternus = Add(p, "TIME_435");
        p.BaseMana = 10; p.UsedMana = 0;
        Check(CanTarget(p, eternus, small) && !CanTarget(p, eternus, big), "only enemies with Health <= 2");
        PlayEntity(g, p, eternus, small);
        Check(small.Controller == p && small.Zone == p.BoardZone, "control taken");
    }

    private static void CleansingLightspawn()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Hero.Damage = 10;
        var golem = Summon(p.Opponent, "CS2_186");
        Play(g, p, "TIME_427", golem);
        Check(golem.Damage == 3 && p.Hero.Damage == 7, "3 damage (its Health), Lifesteal heals 3");
    }

    private static void Garona()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1; var o = p.Opponent;
        var llane = Add(o, "TIME_875t");
        o.Hero.Damage = 1; o.Hero.Armor = 5;
        Play(g, p, "TIME_875");
        Check(llane.Zone != o.HandZone, "King Llane destroyed");
        Check(o.Hero.Health == 14 && o.Hero.Armor == 5, "29 Health loses 15 (rounded up), armor kept: " + o.Hero.Health);
        var g2 = New(CardClass.ROGUE); var p2 = g2.Player1;
        Play(g2, p2, "TIME_875");
        Check(p2.Opponent.Hero.Health == 30, "no Llane: nothing");
    }

    private static void TickingTimebomb()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var bomb = Summon(p, "TIME_603"); var enemy = Summon(p.Opponent, "CS2_186");
        Kill(g, bomb);
        Check(enemy.Zone != p.Opponent.BoardZone, "Deathrattle destroyed the enemy minion");
    }

    private static void Deios()
    {
        var g = New(); var p = g.Player1;
        Summon(p, "TIME_064"); Summon(p, "TIME_428"); // Yesterloc
        var other = Summon(p, "CS2_182");
        End(g);
        Check(other.Health == 7, "Yesterloc's end of turn effect triggered twice: " + other.Health);
        End(g);
        var g2 = New(); var p2 = g2.Player1;
        Summon(p2, "TIME_064");
        Play(g2, p2, "TIME_002"); // Aeon Wizard: Battlecry gets 2 spells
        Check(p2.HandZone.Count == 4, "Battlecry triggered twice: " + p2.HandZone.Count);
    }

    private static void Chronochiller()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Summon(p, "TIME_617");
        int hand = p.HandZone.Count, theirs = p.Opponent.HandZone.Count;
        End(g);
        Check(p.Opponent.HandZone.Count == theirs + 1, "opponent still draws");
        End(g);
        Check(p.HandZone.Count == hand, "you no longer draw at the start of your turn");
    }

    private static void HourglassAttendant()
    {
        var g = New(); var p = g.Player1;
        var held = (Minion)Add(p, "CS2_168"); var spell = Add(p, "CS2_024");
        var att = Summon(p, "TIME_100");
        Check(att.HasDivineShield, "Divine Shield");
        End(g);
        Check(held.AttackDamage == 3 && held.Health == 2, "hand minion +1/+1");
        End(g);
        Check(held.AttackDamage == 3, "not on the opponent's turn end");
    }

    private static void UndefeatedChampion()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Summon(p.Opponent, "CS2_182");
        var champ = (Minion)Play(g, p, "TIME_872");
        Check(p.Opponent.BoardZone.IsFull && p.Opponent.BoardZone.Skip(1).All(m => m.Card.Cost == 1), "enemy board filled with 1-Cost minions");
        Check(champ.IsRush, "Rush");
    }

    private static void UnleashTheCrocolisks()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "TIME_873");
        Check(p.Hero.Armor == 10, "10 Armor");
        Check(p.Opponent.BoardZone.Count == 2 && p.Opponent.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 3 && m.IsRace(Race.BEAST)), "two 2/3 Beasts for the opponent");
    }

    private static void HoundsOfFury()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1; var o = p.Opponent;
        var raider = Summon(o, "CS2_168");
        Play(g, p, "TIME_443");
        Check(raider.Zone == o.BoardZone && p.BoardZone.Count == 2, "deck with minions: no attack");
        var g2 = New(CardClass.DEMONHUNTER); var p2 = g2.Player1; var o2 = p2.Opponent;
        EmptyDeck(p2); ToDeck(p2, "CS2_024");
        var r2 = Summon(o2, "CS2_168");
        Play(g2, p2, "TIME_443");
        Check(r2.Zone != o2.BoardZone, "first Demon attacked the 1-Health minion");
        Check(o2.Hero.Damage == 3, "second attacked the next lowest (hero): " + o2.Hero.Damage);
    }

    private static void LastingLegacy()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        var held = (Minion)Add(p, "CS2_168");
        Play(g, p, "TIME_449");
        Check(p.Hero.AttackDamage == 4 && held.AttackDamage == 2, "hero +4; deck has minions so hand unchanged");
        End(g);
        Check(p.Hero.AttackDamage == 0, "this turn only");
        End(g);
        EmptyDeck(p);
        Play(g, p, "TIME_449");
        Check(held.AttackDamage == 6, "no minions in deck: hand minion +4");
    }

    private static void WickedBlightspawn()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var w = Summon(p, "END_002");
        Kill(g, w);
        Check(p.Hero.Weapon?.Card.Id == "CS2_082" && p.Hero.Weapon.AttackDamage == 1, "equips a 1/2 Dagger");
        var reborn = p.BoardZone.FirstOrDefault(m => m.Card.Id == "END_002");
        Check(reborn != null, "Reborn");
        Kill(g, reborn);
        Check(p.Hero.Weapon.AttackDamage == 3, "existing weapon +2 Attack instead");
    }

    private static void EnduringRoach()
    {
        var g = New(); var p = g.Player1;
        Summon(p, "END_008");
        p.BaseMana = 10; p.UsedMana = 5;
        HeroPower(g, p, p.Opponent.Hero);
        Check(p.UsedMana == 5, "Fireblast's 2 Mana refreshed, used " + p.UsedMana);
    }

    private static void SlowMotion()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1; var o = p.Opponent;
        var theirs = Add(o, "CS2_182");
        Play(g, p, "TIME_716");
        End(g);
        Check(theirs.Cost == 5, "opponent's cards cost 1 more on their next turn");
        End(g);
        Check(theirs.Cost == 4, "tax ends after that turn");
    }

    private static void DeviousCoyote()
    {
        var g = New(); var p = g.Player1;
        var coyote = Add(p, "TIME_047");
        Play(g, p, "CS2_024", p.Opponent.Hero); Play(g, p, "CS2_024", p.Opponent.Hero);
        g.AuraUpdate();
        Check(coyote.Cost == 3, "5 - 2 hits = 3, got " + coyote.Cost);
        End(g); End(g);
        Check(coyote.Cost == 5, "count resets");
    }

    private static void EndtimeSurvivor()
    {
        var g = New(); var p = g.Player1;
        var a = (Minion)Play(g, p, "END_019");
        Check(a.AttackDamage == 5 && a.HasTaunt, "no damage: 5/6");
        Play(g, p, "CS2_024", p.Hero);
        var b = (Minion)Play(g, p, "END_019");
        Check(b.AttackDamage == 8 && b.Health == 9, "after hero damage: 8/9");
    }

    private static void Liferender()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var yeti = Summon(p.Opponent, "CS2_182");
        var first = Add(p, "TIME_614");
        p.BaseMana = 10; p.UsedMana = 0;
        Check(!CanTarget(p, first, yeti), "no Health change: no target");
        Play(g, p, "CS2_024", p.Hero);
        PlayEntity(g, p, first, yeti);
        Check(yeti.Zone != p.Opponent.BoardZone, "6 damage to the enemy minion");
    }

    private static void PreciseShot()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Add(p, "CS2_168"); var shot = Add(p, "TIME_600"); Add(p, "CS2_168");
        PlayEntity(g, p, shot, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 5, "center of 3: 5 damage");
        var off = Add(p, "TIME_600"); // hand: raider, raider, shot (right edge)
        PlayEntity(g, p, off, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 8, "not centered: 3 damage");
        var even = Add(p, "TIME_600"); Add(p, "CS2_168"); // 4 cards: no exact center
        PlayEntity(g, p, even, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 11, "even hand: 3 damage");
    }

    private static void DimensionalWeaponsmith()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        var minion = (Minion)Add(p, "CS2_168"); var weapon = (Weapon)Add(p, "CS2_106"); var spell = Add(p, "CS2_024");
        Play(g, p, "END_021");
        Check(minion.AttackDamage == 4 && weapon.AttackDamage == 5, "hand minion and weapon +2 Attack");
    }

    private static void OmenOfTheEnd()
    {
        var g = New(); var p = g.Player1;
        int theirs = p.Opponent.DeckZone.Count;
        Play(g, p, "END_035");
        Check(p.Opponent.DeckZone.Count == theirs, "deck not empty: nothing");
        EmptyDeck(p);
        Play(g, p, "END_035");
        Check(p.Opponent.DeckZone.Count == theirs - 5 && p.Opponent.GraveyardZone.Count(c => c.Card.Id == "CS2_182") >= 5, "top 5 enemy deck cards destroyed");
    }

    private static void Chronikar()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "END_006");
        Check(p.Hero.AttackDamage == 3, "this turn");
        End(g); Check(p.Hero.AttackDamage == 0, "gone at turn end"); End(g);
        Check(p.Hero.AttackDamage == 3, "next turn");
        End(g); End(g);
        Check(p.Hero.AttackDamage == 3, "turn after");
        End(g); End(g);
        Check(p.Hero.AttackDamage == 0, "then no more");
    }

    private static void HardlightProtector()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        p.Hero.Damage = 5;
        var m = (Minion)Play(g, p, "TIME_015");
        Check(p.Hero.Damage == 2 && p.Hero.HasDivineShield && m.HasDivineShield, "restore 3, hero and minion Divine Shield");
        End(g);
        Play(g, p.Opponent, "CS2_024", p.Hero);
        Check(p.Hero.Damage == 2 && !p.Hero.HasDivineShield, "hero shield absorbs a hit");
    }

    private static void TemporalTraveler()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var t = Summon(p, "TIME_434"); var enemy = Summon(p.Opponent, "CS2_186");
        Kill(g, t);
        Check(enemy.Damage == 4, "4/1 Shadow attacked the enemy minion");
        Check(p.BoardZone.All(m => m.Card.Id != "TIME_434t"), "Shadow died to the counterattack");
        var g2 = New(CardClass.PRIEST); var p2 = g2.Player1;
        var t2 = Summon(p2, "TIME_434");
        Kill(g2, t2);
        Check(p2.Opponent.Hero.Damage == 0 && p2.BoardZone.Count == 1, "no enemy minion: Shadow stays, does not hit the hero");
    }

    private static void PMMInfinitizer()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        var yeti = Summon(p, "CS2_182"); yeti.IsExhausted = false;
        var enemy = Summon(p.Opponent, "CS2_168");
        Play(g, p, "TIME_043", yeti);
        Check(yeti.AttackDamage == 8 && yeti.Health == 8, "set to 8/8");
        Check(!p.Options().Any(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source?.Id == yeti.Id && o.Target?.Id == p.Opponent.Hero.Id)
            && p.Options().Any(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source?.Id == yeti.Id && o.Target?.Id == enemy.Id), "can't attack heroes this turn, minions fine");
        End(g); End(g);
        Check(p.Options().Any(o => o.PlayerTaskType == PlayerTaskType.MINION_ATTACK && o.Source?.Id == yeti.Id && o.Target?.Id == p.Opponent.Hero.Id), "next turn it may attack the hero");
    }

    private static void ManifestedTimeways()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Play(g, p, "TIME_019");
        Check(p.Opponent.Hero.Damage == 0, "no Aura: nothing");
        Play(g, p, "TIME_700"); // Chronological Aura
        var enemy = Summon(p.Opponent, "CS2_186");
        Play(g, p, "TIME_019");
        Check(p.Opponent.Hero.Damage == 3 && enemy.Damage == 3, "with an Aura: 3 to all enemies");
    }

    private static void Activate(Game g, Controller p, IPlayable location, ICharacter target = null)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.ACTIVATE_LOCATION
            && t.Source?.Id == location.Id && t.Target?.Id == target?.Id);
        Check(task != null && g.Process(task), "location activation accepted: " + location.Card.Id);
    }

    private static void HeroAttack(Game g, Controller p, ICharacter target)
    {
        var task = p.Options().FirstOrDefault(t => t.PlayerTaskType == PlayerTaskType.HERO_ATTACK && t.Target?.Id == target.Id);
        Check(task != null && g.Process(task), "hero attack accepted");
    }

    private static void BloodDraw()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        var draw = Add(p, "TIME_612");
        p.BaseMana = 10; p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == draw.Id);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0 && p.Hero.Damage == 3, "paid 3 Health, no Mana: used " + p.UsedMana + " damage " + p.Hero.Damage);
        Check(p.Choice != null && p.Choice.Choices.Count == 3 && p.Choice.Choices.All(c => g.IdEntityDic[c].Card.Type == CardType.SPELL), "Discover offers three spells");
    }

    private static void Circadiamancer()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TIME_102");
        var eight = p.HandZone.Single();
        Check(eight.Card.Cost == 8 && eight.Card.Type == CardType.MINION && eight.Cost == 8, "an 8-Cost minion");
        End(g);
        Check(eight.Cost == 8, "not on the opponent's turn");
        End(g);
        Check(eight.Cost == 7, "1 less at the start of your turn");
        End(g); End(g);
        Check(eight.Cost == 6, "and again each of your turns");
    }

    private static void CryofrozenChampion()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Kill(g, Summon(p, "TIME_613"));
        var got = p.HandZone.Single();
        Check(got.Card.Rarity == Rarity.LEGENDARY && got.Card.Type == CardType.MINION && got.Cost == Math.Max(0, got.Card.Cost - 1), "Legendary minion, 1 less");
    }

    private static void SemiStablePortal()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TIME_000");
        var got = p.HandZone.Single(c => c.Card.Type == CardType.MINION);
        Check(got.Cost == Math.Max(0, got.Card.Cost - 3), "minion 3 less");
    }

    private static void MendTheTimeline()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        p.Hero.Damage = 25;
        Play(g, p, "TIME_018");
        var spells = p.HandZone.Where(c => c.Card.Type == CardType.SPELL).ToArray();
        Check(spells.Length == 2 && p.Hero.Damage == 25 - spells.Sum(s => s.Cost), "two Holy spells, heal = their Costs");
    }

    private static void StadiumAnnouncer()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "TIME_034");
        var mine = p.Hero.Weapon; var theirs = p.Opponent.Hero.Weapon;
        Check(mine != null && theirs != null, "both equip");
        Check(mine.AttackDamage == mine.Card.ATK + 1 && mine.Durability == mine.Card[GameTag.DURABILITY] + 1, "yours +1/+1");
        Check(theirs.AttackDamage == theirs.Card.ATK, "theirs plain");
    }

    private static void BygoneDoomspeaker()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1; var o = p.Opponent;
        Add(p, "CS2_168"); Add(p, "CS2_168"); Add(o, "CS2_168"); Add(o, "CS2_168");
        Play(g, p, "TIME_008");
        Check(p.HandZone.Count == 1 && o.HandZone.Count == 1, "both discard one");
    }

    private static void ChronoDaggers()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TIME_001");
        Check(p.Opponent.Hero.Damage == 6, "three 2-damage knives");
    }

    private static void AeonRend()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1; var o = p.Opponent;
        var a = Summon(o, "CS2_186"); var b = Summon(o, "CS2_186");
        Play(g, p, "TIME_441");
        var hit = new ICharacter[] { a, b, o.Hero }.Where(c => c.Damage > 0).ToArray();
        Check(hit.Length == 2 && hit.All(c => c.Damage == 4), "two different enemies take 4");
    }

    private static void CeaseToExist()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var e = Summon(p.Opponent, "EX1_096"); int hand = p.Opponent.HandZone.Count;
        Play(g, p, "TIME_433");
        Check(e.Zone != p.Opponent.BoardZone && p.Opponent.HandZone.Count == hand, "silenced and destroyed (no Deathrattle)");
    }

    private static void PortalVanguard()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TIME_003");
        var drawn = (Minion)p.HandZone.Single();
        Check(drawn.AttackDamage == 6 && drawn.Health == 7, "drawn minion +2/+2");
    }

    private static void InstantMultiverse()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        Play(g, p, "TIME_014");
        int total = p.BoardZone.Sum(m => m.Card.Cost);
        Check(p.BoardZone.Count >= 1 && total <= 12, "12 Mana worth, got " + total);
        Check(p.OverloadOwed == 3, "Overload (3)");
    }

    private static void ShredOfTime()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Play(g, p, "TIME_025");
        Check(p.DeckZone.Count(c => c.Card.Id == "TIME_025t") == 2, "two Shreds shuffled");
        var g2 = New(CardClass.WARLOCK); var p2 = g2.Player1;
        var shred = ToDeck(p2, "TIME_025t");
        int hand = p2.HandZone.Count;
        End(g2); End(g2);
        Check(p2.Hero.Damage == 3 && shred.Zone != p2.HandZone && p2.HandZone.Count == hand + 1, "drawn: 3 to your hero, replacement drawn");
    }

    private static void TachyonBarrage()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        Play(g, p, "TIME_027");
        Check(p.Opponent.Hero.Damage == 6 && p.DeckZone.Count(c => c.Card.Id == "TIME_025t") == 2, "6 split among enemies, two Shreds");
    }

    private static void ShredCasters()
    {
        var g = New(CardClass.WARLOCK); var p = g.Player1;
        var plain = (Minion)Play(g, p, "TIME_028");
        Check(plain.AttackDamage == 4, "no Shred: no buff");
        ToDeck(p, "TIME_025t");
        var buffed = (Minion)Play(g, p, "TIME_028");
        Check(buffed.AttackDamage == 7 && buffed.Health == 7 && p.Hero.Damage == 3 && p.DeckZone.All(c => c.Card.Id != "TIME_025t"), "Shred cast from deck: 3 to hero, +3/+3");
        ToDeck(p, "TIME_025t");
        Play(g, p, "TIME_029");
        Check(p.BoardZone.Count(m => m.Card.Id == "TIME_029") == 2, "Velocidrake copy");
    }

    private static void SoldierOfTheInfinite()
    {
        var g = New(); var p = g.Player1;
        var s = (Minion)Play(g, p, "TIME_051");
        Check(s.AttackDamage == 6 && s.Health == 5 && s.IsRush, "6/5 Rush");
    }

    private static void ClockworkRager()
    {
        var g = New(); var p = g.Player1;
        var a = (Minion)Play(g, p, "TIME_048");
        Check(a.Health == 2, "first turn: +1 Health, got " + a.Health);
        End(g); End(g);
        var b = (Minion)Play(g, p, "TIME_048");
        Check(b.Health == 3, "second turn: +2 Health");
    }

    private static void HeldDragon()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "TIME_006");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].HasTaunt && p.BoardZone[0].Health == 4, "one 0/4 Taunt");
        Add(p, "NEW1_023");
        Play(g, p, "TIME_006");
        Check(p.BoardZone.Count == 3, "holding a Dragon: another");
        var keeper = (Minion)Play(g, p, "TIME_062");
        Check(keeper.HasTaunt && keeper.HasDivineShield, "Chronicle Keeper with a held Dragon");
        var g2 = New(); var p2 = g2.Player1;
        var plain = (Minion)Play(g2, p2, "TIME_062");
        Check(!plain.HasTaunt && !plain.HasDivineShield, "no Dragon held: nothing");
    }

    private static void Discounts()
    {
        var g = New(); var p = g.Player1;
        var drake = Add(p, "END_033"); var serpent = Add(p, "TIME_022");
        g.AuraUpdate();
        Check(drake.Cost == 7 && serpent.Cost == 8, "full Cost");
        Add(p, "NEW1_023"); Summon(p.Opponent, "TIME_046"); g.AuraUpdate();
        Check(drake.Cost == 4, "Slitherdrake 3 less with another Dragon held");
        Check(serpent.Cost == 4, "Serpent 4 less with a Dormant minion (either side)");
    }

    private static void SpellDamage()
    {
        var g = New(); var p = g.Player1;
        var seer = Summon(p, "END_022");
        var a = Summon(p.Opponent, "CS2_186");
        Play(g, p, "CS2_024", a);
        Check(a.Damage == 3, "undamaged Seer: no Spell Damage");
        seer.Damage = 1; g.AuraUpdate();
        var b = Summon(p.Opponent, "CS2_186");
        Play(g, p, "CS2_024", b);
        Check(b.Damage == 5, "damaged Seer: +2, got " + b.Damage);
        var g2 = New(); var p2 = g2.Player1;
        Summon(p2, "TIME_856");
        var c = Summon(p2.Opponent, "CS2_186");
        Play(g2, p2, "CS2_024", c);
        Check(c.Damage == 5, "Algeth'ar Instructor Spell Damage +2, got " + c.Damage);
    }

    private static void FragmentOfNothing()
    {
        var g = New(); var p = g.Player1;
        Summon(p, "END_026"); var golem = Summon(p.Opponent, "CS2_186");
        int hand = p.HandZone.Count;
        Play(g, p, "CS2_024", golem);
        Check(p.HandZone.Count == hand + 1, "spell on a minion draws");
        Play(g, p, "CS2_024", p.Opponent.Hero);
        Check(p.HandZone.Count == hand + 1, "spell on a hero does not");
    }

    private static void PrimordialOverseer()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var overseer = (Minion)Add(p, "TIME_213");
        var mine = Summon(p, "CS2_186");
        Play(g, p, "TIME_212", mine); // Lightning Rod, Nature
        int hand = p.HandZone.Count;
        PlayEntity(g, p, overseer);
        Check(overseer.AttackDamage == 3 && overseer.Health == 4 && p.HandZone.Count == hand, "+1/+1 and a draw (hand " + p.HandZone.Count + ")");
        var g2 = New(CardClass.SHAMAN); var p2 = g2.Player1;
        var plain = (Minion)Play(g2, p2, "TIME_213");
        Check(plain.AttackDamage == 2, "no Nature spell held: plain");
    }

    private static void Stormrook()
    {
        var g = New(CardClass.SHAMAN); var p = g.Player1;
        var rook = Summon(p, "TIME_217");
        Play(g, p, "TIME_212", rook);
        Check(rook.Damage == 0 && p.BoardZone.Count == 2 && p.BoardZone.Any(m => m != rook && m.Card.Cost == 5), "summoned a 5-Cost instead of damage");
    }

    private static void DoomsdayPrepper()
    {
        var g = New(CardClass.DEMONHUNTER); var p = g.Player1;
        Play(g, p, "TIME_021");
        Check(p.Hero.IsImmune, "Outcast (only card): hero Immune");
        End(g);
        Check(p.Hero.IsImmune, "through the opponent's turn");
        End(g);
        Check(!p.Hero.IsImmune, "until your next turn");
        Add(p, "CS2_168"); var mid = Add(p, "TIME_021"); Add(p, "CS2_168");
        PlayEntity(g, p, mid);
        Check(!p.Hero.IsImmune, "from the middle: nothing");
    }

    private static void Flashback()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TIME_711");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.Card.Cost == 1 && m.AttackDamage == m.Card.ATK), "two 1-Cost minions");
        var g2 = New(CardClass.ROGUE); var p2 = g2.Player1;
        Play(g2, p2, "GAME_005");
        Play(g2, p2, "TIME_711");
        Check(p2.BoardZone.Count == 2 && p2.BoardZone.All(m => m.AttackDamage == m.Card.ATK + 1), "Combo: +1 Attack");
    }

    private static void Dethrone()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        var a = Summon(p.Opponent, "CS2_186");
        Play(g, p, "TIME_712", a);
        Check(a.Zone != p.Opponent.BoardZone && p.BoardZone.Count == 0, "destroyed, no Combo");
        var b = Summon(p.Opponent, "CS2_186");
        Play(g, p, "GAME_005");
        Play(g, p, "TIME_712", b);
        Check(b.Zone != p.Opponent.BoardZone && p.BoardZone.Count == 1 && p.BoardZone[0].Card.Cost == 8, "Combo: random 8-Cost");
    }

    private static void TroubledDouble()
    {
        var g = New(CardClass.ROGUE); var p = g.Player1;
        Play(g, p, "TIME_710");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].HasStealth, "no Combo: one, Stealth");
        Play(g, p, "TIME_710");
        Check(p.BoardZone.Count == 3, "Combo: a copy");
    }

    private static void Copies()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Play(g, p, "TIME_605");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.IsRush && m.CantBeTargetedBySpells), "Epoch Stalker and a copy, Rush Elusive");
        var g2 = New(); var p2 = g2.Player1;
        Play(g2, p2, "TIME_059");
        Check(p2.BoardZone.Count == 3 && p2.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 1), "three 2/1 Paradoxes");
    }

    private static void EbbAndFlow()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        var plain = Add(p, "TIME_702");
        PlayEntity(g, p, plain, p.Opponent.Hero);
        Check(p.Opponent.Hero.Damage == 3 && p.Hero.Armor == 0, "3 damage, no Armor");
        var held = Add(p, "TIME_702");
        Play(g, p, "CS2_168");
        PlayEntity(g, p, held, p.Opponent.Hero);
        Check(p.Hero.Armor == 5, "played a minion while holding: 5 Armor");
    }

    private static void KingMaluk()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        Add(p, "CS2_168"); Add(p, "CS2_024");
        Play(g, p, "TIME_042");
        Check(p.HandZone.Count == 1 && p.HandZone[0].Card.Id == "TIME_042t", "hand discarded, Infinite Banana");
        var target = Summon(p, "CS2_168");
        PlayEntity(g, p, p.HandZone[0], target);
        Check(target.AttackDamage == 3 && target.Health == 2 && p.HandZone.Single().Card.Id == "TIME_042t", "Banana +1/+1 and returns");
    }

    private static void PrecursoryStrike()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        Play(g, p, "TIME_750", p.Opponent.Hero);
        Check(p.HandZone.Count == 0 && p.Opponent.Hero.Damage == 3, "no big minion held: no draw");
        Add(p, "CS2_186");
        Play(g, p, "TIME_750", p.Opponent.Hero);
        Check(p.HandZone.Count == 2 && p.HandZone.All(c => c is Minion), "holding a 5+ Cost minion: draw a minion");
    }

    private static void HandHealth()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        var held = (Minion)Add(p, "CS2_168"); var mine = Summon(p, "CS2_182");
        Play(g, p, "TIME_447", mine);
        Check(mine.HasDivineShield && held.Health == 3, "Divine Shield, hand +2 Health");
        Play(g, p, "TIME_037");
        Check(held.Health == 5 && p.HandZone.OfType<Minion>().Count() == 2, "Disciple draws a minion and gives +2 Health");
        Check(p.HandZone.OfType<Minion>().All(m => m.Health == m.Card.Health + (m == held ? 4 : 2)), "drawn minion also buffed");
    }

    private static void AmberPriestess()
    {
        var g = New(CardClass.PRIEST); var p = g.Player1;
        p.Hero.Damage = 10;
        Play(g, p, "TIME_431", p.Hero);
        Check(p.Hero.Damage == 6, "heals 4 (its Health)");
    }

    private static void MemoriamManifest()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Check(Cards.FromId("TIME_610t2").IsRace(Race.UNDEAD), "test Undead");
        Play(g, p, "TIME_616");
        Check(p.BoardZone.Count == 0, "no Undead died: nothing");
        Kill(g, Summon(p, "TIME_610t2")); Kill(g, Summon(p, "CS2_186"));
        Play(g, p, "TIME_616");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "TIME_610t2", "resummons the Undead, not the higher-Cost non-Undead");
    }

    private static void SplinteredReality()
    {
        var g = New(CardClass.DRUID); var p = g.Player1;
        Play(g, p, "END_009");
        Check(p.BoardZone.Count == 2 && p.BoardZone.All(m => m.AttackDamage == 2 && m.Health == 2), "two 2/2 Treants");
        Kill(g, p.BoardZone[0]);
        Play(g, p, "END_009");
        Check(p.BoardZone.Count(m => m.AttackDamage == 3 && m.Health == 3) == 2, "+1/+1 per dead Treant");
    }

    private static void WingedAberration()
    {
        var g = New(); var p = g.Player1;
        var a = (Minion)Play(g, p, "END_032");
        Check(a.IsRush && !a.IsImmune && !a.HasWindfury && p.OverloadOwed == 0, "no Combo: plain Rush");
        Play(g, p, "GAME_005");
        var b = (Minion)Play(g, p, "END_032");
        Check(b.IsImmune && b.HasWindfury && p.OverloadOwed == 2, "Combo: Overload 2, Immune, Windfury");
        End(g);
        Check(!b.IsImmune && b.HasWindfury, "Immune this turn only");
    }

    private static void Chronoclaws()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "END_016");
        var cheap = Add(p, "CS2_168"); var dear = Add(p, "CS2_186");
        HeroAttack(g, p, p.Opponent.Hero);
        Check(dear.Zone != p.HandZone && cheap.Zone == p.HandZone && p.Opponent.Hero.Damage == 4, "discarded the highest Cost");
    }

    private static void GladiatorialCombat()
    {
        var g = New(CardClass.WARRIOR); var p = g.Player1;
        int deck = p.DeckZone.Count;
        Play(g, p, "TIME_870");
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_182" && p.DeckZone.Count == deck - 1, "minion summoned from deck");
        var tiger = p.Opponent.BoardZone.Single();
        Check(tiger.AttackDamage == 5 && tiger.Health == 5 && tiger.HasStealth, "5/5 Stealth Tiger for the opponent");
    }

    private static void CyborgPatriarch()
    {
        var g = New(); var p = g.Player1;
        var c = (Minion)Play(g, p, "TIME_046");
        Check(c.IsDormant, "Dormant");
        for (int i = 0; i < 4; i++) End(g);
        Check(c.IsDormant, "still Dormant after 2 of your turns");
        End(g); End(g);
        Check(!c.IsDormant && c.HasTaunt, "awake with Taunt after 3 turns");
    }

    private static void PaltryFlutterwing()
    {
        var g = New(); var p = g.Player1;
        Kill(g, Summon(p, "TIME_058"));
        var m = p.BoardZone.Single();
        Check(m.Card.Cost == 2 && m.IsDormant, "Dormant 2-Cost minion");
    }

    private static void DangerousVariant()
    {
        var g = New(); var p = g.Player1;
        var v = Summon(p, "TIME_049");
        End(g);
        Check(p.BoardZone[0].Card.Id == "TIME_049", "not on the opponent's turn");
        End(g);
        Check(p.BoardZone[0].Card.Id != "TIME_049" && p.BoardZone[0].Card.Cost == 5, "a 5-Cost minion at your turn start");
    }

    private static void UnknownVoyager()
    {
        var g = New(); var p = g.Player1;
        var v = Summon(p, "TIME_055");
        Play(g, p, "CS2_024", v);
        Check(p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id != "TIME_055" && p.BoardZone[0].Card.Cost == 7, "a 7-Cost minion after surviving");
        var g2 = New(); var p2 = g2.Player1;
        var w = Summon(p2, "TIME_055");
        Play(g2, p2, "CS2_029", w); // Fireball kills it
        Check(p2.BoardZone.Count == 0, "no transform when it dies");
    }

    private static void AccelerationAura()
    {
        var g = New(); var p = g.Player1;
        Play(g, p, "END_011");
        End(g); p.BaseMana = 4; End(g);
        Check(p.TemporaryMana == 1, "a temporary Mana Crystal at your turn start, got " + p.TemporaryMana);
    }

    private static void ChronologicalAura()
    {
        var g = New(CardClass.PALADIN); var p = g.Player1;
        Play(g, p, "TIME_700");
        End(g);
        var drake = p.BoardZone.Single();
        Check(drake.AttackDamage == 3 && drake.Health == 5 && drake.HasTaunt && drake.IsRace(Race.DRAGON), "3/5 Taunt Dragon at your turn end");
    }

    private static void PastSilvermoon()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1;
        var e = Summon(p.Opponent, "CS2_186");
        var loc = Play(g, p, "TIME_810");
        Activate(g, p, loc);
        Check(e.Damage == 5 && p.Opponent.Hero.Damage == 0, "5 to the only enemy minion");
    }

    private static void FlamesOfInfinity()
    {
        var g = New(); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "END_024");
        var big = Summon(o, "CS2_186"); var small = Summon(o, "CS2_168");
        End(g);
        Check(big.Zone == o.BoardZone, "not at your own turn end");
        End(g);
        Check(big.Zone != o.BoardZone && small.Zone == o.BoardZone, "highest Health enemy minion destroyed at their turn end");
    }

    private static void UntimelyDeath()
    {
        var g = New(CardClass.HUNTER); var p = g.Player1; var o = p.Opponent;
        Play(g, p, "TIME_620");
        var raider = Play(g, p, "CS2_168");
        End(g);
        Play(g, o, "CS2_024", (Minion)raider);
        Check(raider.Zone != p.BoardZone && p.BoardZone.Count == 1 && p.BoardZone[0].Card.Id == "CS2_168", "resummoned");
        Check(p.SecretZone.Count == 0, "secret used");
    }

    private static void EndtimeMurozond()
    {
        var g = New(); var p = g.Player1;
        p.Hero.Damage = 20;
        Play(g, p, "END_037");
        Check(p.BoardZone.IsFull && p.BoardZone.Skip(1).All(m => m.IsRace(Race.DRAGON)), "board filled with Dragons");
        Check(p.Hero.Damage == 0, "fully healed");
        End(g);
        Check(g.CurrentPlayer == p.Opponent, "opponent's turn");
        End(g);
        Check(g.CurrentPlayer == p.Opponent, "your next turn skipped");
        End(g);
        Check(g.CurrentPlayer == p, "then normal");
    }

    private static void ForgottenMillennium()
    {
        var g = New(CardClass.DEATHKNIGHT); var p = g.Player1;
        Play(g, p, "TIME_615");
        Check(p.HandZone.IsFull && p.HandZone.All(c => c.Card.IsRace(Race.UNDEAD)), "hand filled with Undead");
        var pick = p.HandZone.First(c => c.Cost > 0 && c.Cost < 20);
        int cost = pick.Cost;
        p.UsedMana = 0;
        var task = p.Options().First(t => t.PlayerTaskType == PlayerTaskType.PLAY_CARD && t.Source?.Id == pick.Id);
        Check(g.Process(task), "played");
        Check(p.UsedMana == 0 && p.Hero.Damage >= cost, "paid Health, not Mana");
    }
}
