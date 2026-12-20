using System.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client
{
    /// <summary>Typed card modules keyed by dbfId, applied after legacy definitions are loaded.</summary>
    public static class EffectModules
    {
        private static readonly Dictionary<int, string> Modules = new Dictionary<int, string>();
        private static readonly IReadOnlyDictionary<int, string> Registry = new ReadOnlyDictionary<int, string>(Modules);
        public static IReadOnlyDictionary<int, string> ByDbfId { get { _ = Cards.Count; return Registry; } }

        /// <summary>The cards upstream's Dungeon Run and Monster Hunt modules script. Owner decision 2026-12-17: upstream's
        /// modes are the default and their scripts win, so the fork's run content does not script or shape these cards.</summary>
        internal static readonly Lazy<HashSet<string>> UpstreamAdventureIds = new Lazy<HashSet<string>>(() =>
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            Adventures.DungeonRunCards.Apply((dbfId, id, configure) => ids.Add(id));
            Adventures.MonsterHuntCards.Apply((dbfId, id, configure) => ids.Add(id));
            ids.ExceptWith(Adventures.ForkWinsCards.Ids); // owner 2026-12-19: the fork's script wins on these
            return ids;
        });

        internal static void Apply(Dictionary<string, Card> cards)
        {
            void Register(int dbfId, string id, Action<Card> configure = null)
            {
                var card = cards[id];
                if (card.AssetId != dbfId) throw new InvalidOperationException("Effect module identity mismatch: " + id);
                configure?.Invoke(card);
                if (card.Dormant != null) Actions.DormantRules.Validate(card, cards);
                Modules.Add(dbfId, id);
            }
            Register(BuildABeast.DbfId, "ICC_828p", BuildABeast.Configure);

            ClassHeroes.Apply(Register);
            // Merge of upstream 0.7.0 into the fork: upstream's adventure modules (its Dungeon Run and Monster Hunt) and Wild
            // modules script many cards the fork already scripts (the fork's combined Dungeon Run in CardSets.DungeonRun and its
            // cards waves). The fork's definition wins: such a card keeps the fork's script, and upstream's module skips it
            // (not configured, not listed in ByDbfId). Cards the fork leaves unscripted take upstream's module as before.
            void RegisterUnlessScripted(int dbfId, string id, Action<Card> configure)
            {
                var card = cards[id];
                if (card.Power != null || Actions.StartOfGameRules.HasEffect(card) || PoweredUp.HasCondition(card)) return;
                Register(dbfId, id, configure);
            }
            // Owner decision 2026-12-17: upstream's Dungeon Run and Monster Hunt are the default modes, so their modules
            // script their cards, replacing the fork's script where both have one (the fork's combined Dungeon Run is off).
            void RegisterReplacing(int dbfId, string id, Action<Card> configure)
            {
                // Owner decision 2026-12-19: on the cards of Adventures.ForkWinsCards the fork's script wins again (the
                // pre-2026-12-17 rule: upstream's module only scripts what the fork left unscripted).
                if (Adventures.ForkWinsCards.Ids.Contains(id))
                {
                    // A non-hero card the fork's encounter registry defines wins even with no Power of its own (a vanilla token
                    // such as GILA_BOSS_27t2 Amalgamation, which upstream's module would give an empty Power).
                    if (cards[id].Type != Enums.CardType.HERO && SabberStoneCore.CardSets.DungeonRun.DungeonRunEncounters.IsScripted(id)) return;
                    RegisterUnlessScripted(dbfId, id, configure);
                    return;
                }
                var card = cards[id];
                PoweredUp.Forget(card);
                Actions.StartOfGameRules.Forget(card);
                card.Power = null;
                card.ClearPlayRules();
                // The fork's run heroes carry 30 Health (DungeonRunContent.Hero); upstream's use the client's printed Health.
                if (card.Type == Enums.CardType.HERO && Loader.ClientOverlay.Data.Cards.FirstOrDefault(d => d.CardId == id) is { } row
                    && row.Tags != null && row.Tags.TryGetValue(((int)Enums.GameTag.HEALTH).ToString(), out int health) && health > 0)
                    card.SetPrintedHealth(health);
                Register(dbfId, id, configure);
            }
            Adventures.DungeonRunCards.Apply(RegisterReplacing);
            Adventures.MonsterHuntCards.Apply(RegisterReplacing);
            Sets.Legacy.LegacyWildCards.Apply(Register);
            Sets.Legacy.LegacyLootCards.Apply(Register);

            Sets.LocationCards.Apply(Register);
            WildModules.Apply(Register, RegisterUnlessScripted);
            // Per-set registries also define the collectible stress corpus.
            void RegisterStandard(int dbfId, string id, Action<Card> configure)
            {
                Register(dbfId, id, configure);
                StandardSets.Record(cards[id]);
            }
            Sets.BECards.Apply(RegisterStandard);
            Sets.CataclysmCards.Apply(RegisterStandard);
            Sets.EmeraldDreamCards.Apply(RegisterStandard);
            Sets.EscapeFromVioletHoldCards.Apply(RegisterStandard);
            Sets.TheLostCityCards.Apply(RegisterStandard);
            Sets.TimeTravelCards.Apply(RegisterStandard);
            // Current CORE cards whose legacy originals are unscripted register like Standard set cards.
            Sets.CoreNeutralACards.Apply(RegisterStandard);
            Sets.CoreNeutralBCards.Apply(RegisterStandard);
            Sets.CorePriestPaladinCards.Apply(RegisterStandard);
            Sets.CoreMageWarriorShamanCards.Apply(RegisterStandard);
            Sets.CoreDemonHunterCards.Apply(RegisterStandard);
            Sets.CoreHunterRogueCards.Apply(RegisterStandard);
            Sets.CoreDruidWarlockCards.Apply(RegisterStandard);
            Sets.CoreDeathKnightCards.Apply(RegisterStandard);

            StandardCardAttribute.Apply(RegisterStandard);

            // Cards wave 2 (AddedCards): Wild cards, so Register and never RegisterStandard.
            Sets.Wave2Cards.Apply(Register);

            // Components retain their data and legacy dynamic-card composition, not empty replacement powers.
            foreach (var component in BuildABeast.Components) Register(component.Key, component.Value);
        }
    }
}
