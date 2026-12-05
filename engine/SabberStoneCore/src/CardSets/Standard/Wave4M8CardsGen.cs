using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Actions;
using SabberStoneCore.Auras;
using SabberStoneCore.Conditions;
using SabberStoneCore.Enchants;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;
using SabberStoneCore.Tasks.SimpleTasks;
using SabberStoneCore.Triggers;
using SabberStoneCore.src.Loader;
using static SabberStoneCore.CardSets.Standard.Wave4M2CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M3CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M4CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M5CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M6CardsGen;
using static SabberStoneCore.CardSets.Standard.Wave4M7CardsGen;

namespace SabberStoneCore.CardSets.Standard
{
    /// <summary>
    /// Cards wave 4, batch M8: Murder at Castle Nathria (Wave4M8MawCardsGen: the MAW_ cards; Wave4M8RevACardsGen, Wave4M8RevBCardsGen: the
    /// REV_ cards; this file holds their shared pieces). Comments: id, type, the template.
    /// </summary>
    public static class Wave4M8CardsGen
    {
        internal static Dictionary<PlayReq, int> Friendly(params PlayReq[] more) => Req(new[] { PlayReq.REQ_TARGET_TO_PLAY, PlayReq.REQ_FRIENDLY_TARGET }.Concat(more).ToArray());

        internal static bool Alive(IPlayable p) => p != null && !p.ToBeDestroyed && !(p is ICharacter c && (c.Health <= 0 || c.IsDead));

        /// <summary>The entity with the id (a minion, a card...) or null.</summary>
        internal static IPlayable ById(Game game, int id) => id != 0 && game.IdEntityDic.TryGetValue(id, out var e) ? e as IPlayable : null;

        /// <summary>The Secret spells (cards) of the pool of the class of the match, of any class but the given one.</summary>
        internal static Card[] SecretsOutsideClass(IEntity source, CardClass own) =>
            PoolOf(source, CardType.SPELL, CardClass.INVALID, c => c.IsSecret && c.Class != own && c.Class != CardClass.NEUTRAL);

        /// <summary>Puts a new Secret of the card into the controller's Secret zone (as casting it), when there is room and it is not a duplicate.</summary>
        internal static bool PutSecret(Game game, Controller controller, Card card)
        {
            if (controller.SecretZone.IsFull || controller.SecretZone.HasSameCard(card)) return false;
            var secret = Entity.FromCard(controller, card) as Spell;
            if (secret == null) return false;
            secret.Power.Trigger?.Activate(secret);
            controller.SecretZone.Add(secret);
            if (controller == game.CurrentPlayer) secret.IsExhausted = true;
            return true;
        }

        /// <summary>Wildseeds: the three Dormant tokens; each awakens after its turns (REV_360t2 equips a 4/3 Greatbow).</summary>
        internal static readonly string[] Wildseeds = { "REV_360t", "REV_360t1", "REV_360t2" };

        internal static void SummonWildseed(Game game, Controller controller, IEntity source, string id)
        {
            if (controller.BoardZone.IsFull) return;
            Summon(game, controller, source, id, SummonSide.SPELL);
        }

        /// <summary>The other cards the controller played this turn (the card being played counts in the controller's tag).</summary>
        internal static int OtherCardsPlayed(Controller controller) => Math.Max(0, controller.NumCardsPlayedThisTurn - 1);

        /// <summary>MAW_032 Tight-Lipped Witness: a Secret does nothing (stays hidden) while an awake Witness is on either board.</summary>
        internal static bool SecretsBlocked(Game game) =>
            game.Player1.BoardZone.Concat(game.Player2.BoardZone).Any(m => (m.Card.Id == "MAW_032" || m.Card.Id == "CORE_MAW_032") && !m.IsSilenced && !m.IsDormant && !m.ToBeDestroyed);

        internal static void AddAll(Dictionary<string, CardDef> cards)
        {
            Wave4M8MawCardsGen.AddAll(cards);
            Wave4M8RevACardsGen.AddAll(cards);
            Wave4M8RevBCardsGen.AddAll(cards);
        }
    }
}
