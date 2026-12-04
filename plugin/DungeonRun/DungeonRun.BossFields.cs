using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.CardSets.DungeonRun;
using SabberStoneCore.Model;

// The boss encounter fields of a run match plan, shared by the combined mode (DungeonRun.ApplyEncounter) and the retail
// adventures (RetailRun.BuildPlan), so both fight the same encounter code. Persistent damage, shrine variants, relay heroes
// and global rules stay in ApplyEncounter: the retail plan carries none of them (RetailAdventureValidator refuses such a boss).
internal sealed partial class DungeonRun
{
    /// <summary>
    /// Sets an imported encounter's plan fields on <paramref name="plan"/>: EncounterId, EncounterDeck, BossGeneratedSecrets,
    /// BossDeck (<paramref name="deckCards"/>), BossSideboards (the sideboards of <paramref name="sideboardDeck"/>, by default
    /// the boss's own deck), BossShrine, the mirror deck, Start, BossOpeningHandBonus, BossForms (form 0 at the plan's current
    /// BossHealth), and PlayerHeroCards (less those listed to skip <paramref name="ownHeroCard"/>). The base plan (player deck,
    /// boss hero, power and Health) must already be set.
    /// </summary>
    internal void ApplyBossFields(DungeonRunBoss boss, RunMatchPlan plan, IReadOnlyList<string> deckCards, string shrine,
        bool catalogAdmission, string ownHeroCard, string sideboardDeck = null)
    {
        plan.EncounterId = boss.Id;
        plan.EncounterDeck = true;
        plan.BossGeneratedSecrets = boss.BossGeneratedSecrets;
        plan.BossDeck = deckCards.Select(Cards.FromId).ToList();
        plan.BossSideboards = Data.BossSideboards.TryGetValue(sideboardDeck ?? boss.Deck, out var boards) ? boards : null;
        plan.BossShrine = shrine;
        // Family 11: a mirror-deck boss (Face Collector) plays a copy of the run deck as this fight plays it, less the cards the
        // admission table does not admit for a boss; a Fabled bundle the filter split is left out whole (FabledRules); with
        // fewer than MinDeck cards left, or a copy the Fabled rules still refuse, it keeps the row's own deck.
        if (boss.HasFlag(DungeonRunEncounterData.MirrorDeck))
        {
            var mirror = plan.PlayerDeck.Where(c => DungeonRunAdmission.Classify(c, c.Id, AdmitScope.Boss, null, catalogAdmission).Admitted).ToList();
            if (SabberStoneCore.Actions.FabledRules.DeckErrors(mirror.Select(c => c.Id)).Any())
                mirror.RemoveAll(c => SabberStoneCore.Actions.FabledRules.IsFabled(c.Id) || SabberStoneCore.Actions.FabledRules.IsCompanion(c.Id));
            if (mirror.Count >= DungeonRunEncounterData.MinDeck && !SabberStoneCore.Actions.FabledRules.DeckErrors(mirror.Select(c => c.Id)).Any())
            {
                plan.BossDeck = mirror;
                plan.BossSideboards = null;
            }
        }
        if (boss.Start != null)
        {
            IReadOnlyList<SabberStoneCore.Model.Card> CardsOf(List<string> ids) => ids.Select(Cards.FromId).ToList();
            plan.Start = new RunStart
            {
                BossBoard = CardsOf(boss.Start.BossBoard), PlayerBoard = CardsOf(boss.Start.PlayerBoard), BossDeckAdd = CardsOf(boss.Start.BossDeckAdd),
                PlayerDeckAdd = CardsOf(boss.Start.PlayerDeckAdd), BossHandAdd = CardsOf(boss.Start.BossHandAdd), PlayerHandAdd = CardsOf(boss.Start.PlayerHandAdd),
                BossWeapon = boss.Start.BossWeapon == null ? null : Cards.FromId(boss.Start.BossWeapon), BossArmor = boss.Start.BossArmor,
            };
            plan.BossOpeningHandBonus = boss.Start.BossOpeningHandBonus;
        }
        // Forms: form 0 is the row itself. Persistent damage (ApplyEncounter) puts the boss in the form its remaining Health
        // belongs to, with that form's hero, power, Health and deck already in the plan (RunMatchPlan.BossFormStart).
        int full = plan.BossHealth;
        if (boss.Forms.Count > 0)
        {
            var forms = new List<RunForm> { new RunForm { Hero = plan.BossHero, Power = Cards.FromId(DungeonRunSetup.PowerCardId(boss.Power)), Health = full } };
            foreach (var f in boss.Forms)
                forms.Add(new RunForm
                {
                    Hero = f.Hero == null ? null : Cards.FromId(f.Hero), Power = f.Power == null ? null : Cards.FromId(f.Power), Health = f.Health,
                    HealthAtMost = f.HealthAtMost, OnDeath = f.OnDeath, KeepExcess = f.KeepExcess, Draw = f.Draw,
                    Deck = f.Deck == null ? null : Data.BossDecks[f.Deck].Select(Cards.FromId).ToList(),
                });
            plan.BossForms = forms;
        }
        // The fight-only heroes: hero cards go to the hand after the mulligan.
        foreach (var h in boss.HeroCards.Where(h => !h.SkipFor.Contains(ownHeroCard)))
            plan.PlayerHeroCards.Add(new RunFightHero { Hero = Cards.FromId(h.Hero), Deck = h.Deck.Select(Cards.FromId).ToList(), Passives = h.Passives.ToList() });
    }
}
