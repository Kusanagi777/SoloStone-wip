using System;
using System.Linq;
using SabberStoneCore.Auras;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 8 (facts/README.md, tenth exception): the engine rules its cards need, each acting only when one of those cards is
    /// in the game. Razorscale's Cost floor (TTN_924), the recorded starting hand of Starlight Whelp (TTN_718) and Kologarn's
    /// stolen cards (TTN_330); batch X2: Celestial Aura's 10/10 (GDB_140), Repackage's box (TOY_879) and Pro Gamer's game of
    /// Rock-Paper-Scissors (MIS_916); batch X3: Dr. Stitchensew's chain (<see cref="StitchLast"/>). The scripts are in
    /// <c>CardSets/Standard/Wave8X1CardsGen.cs</c>, <c>Wave8X2CardsGen.cs</c> and <c>Wave8X3CardsGen.cs</c>.
    /// No state of its own: what a rule needs is in entity tags.
    /// </summary>
    public static class Wave8Rules
    {
        /// <summary>Entity tag: the id of the Kologarn that put this card in its controller's hand (0: none). Kept through a return
        /// to the hand (Entity.Reset), dropped when the card dies.</summary>
        public const GameTag StolenBy = (GameTag)35993;

        /// <summary>The enchantment of Razorscale's aura on the cards in both hands ("Costs at least (2).").</summary>
        internal const string RazorsEdge = "TTN_924e";

        /// <summary>
        /// TTN_924 Razorscale: "Cards can't cost less than (2)." A card in a hand costs at least (2) while a Razorscale's aura is
        /// active. The floor applies after every other change of the Cost (hearthstone.wiki.gg: it takes priority over the usual
        /// order, so no card ever costs less than 2).
        /// </summary>
        internal static int CostFloor(Playable source, int amount)
        {
            if (amount >= 2 || source.Zone == null || source.Zone.Type != Zone.HAND) return amount;
            foreach (var aura in source.Game.Auras)
                if (aura is Aura a && a.EnchantmentCard != null && a.EnchantmentCard.Id == RazorsEdge && a.AppliesTo(source.Id)) return 2;
            return amount;
        }

        /// <summary>Entity tag: 1 + the Cost Razorscale's floor last showed the client for this hand card (0: the floor does not raise it).</summary>
        public const GameTag FloorShown = (GameTag)36000;

        /// <summary>Game tag: some hand card shows a Cost Razorscale's floor raised (1), so the next aura update looks again.</summary>
        public const GameTag FloorWatch = (GameTag)36001;

        /// <summary>
        /// The client reads COST tags, not the engine's Cost getter: at every aura update, while a Razorscale aura is active or a hand
        /// card still shows a raised Cost, a hand card whose floored Cost differs from what was last shown gets a COST tag change (the
        /// floor starts, ends, or meets a card that entered the hand). Nothing in a game without Razorscale.
        /// </summary>
        internal static void PublishCostFloor(Game game)
        {
            bool active = false;
            foreach (var aura in game.Auras)
                if (aura is Aura a && a.EnchantmentCard != null && a.EnchantmentCard.Id == RazorsEdge) { active = true; break; }
            if (!active && game[FloorWatch] == 0) return;
            bool watch = false;
            foreach (var player in new[] { game.Player1, game.Player2 })
                foreach (var card in player.HandZone)
                {
                    if (!(card is Playable playable)) continue;
                    int cost = playable.Cost;
                    bool raised = active && cost != CostRules.CostBeforeFloor(playable, playable.NumericCost);
                    int shown = playable[FloorShown];
                    if (raised) watch = true;
                    if (raised ? shown == cost + 1 : shown == 0) continue;
                    playable[FloorShown] = raised ? cost + 1 : 0;
                    if (game.History) game.PowerHistory.Add(PowerHistoryBuilder.TagChange(playable.Id, GameTag.COST, cost));
                }
            game[FloorWatch] = watch ? 1 : 0;
        }

        /// <summary>TTN_718 Starlight Whelp reads the starting hand (TurnQueueRules.StartingHand): it is recorded when a starting deck holds one.</summary>
        internal static bool CapturesOpening(Game game)
        {
            var whelp = Cards.FromId("TTN_718");
            return whelp != null && game.Player1.DeckCards.Concat(game.Player2.DeckCards).Any(card => card.IsSameCardAs(whelp));
        }

        /// <summary>Whether the entity keeps <see cref="StolenBy"/> through a reset: it was not a dead minion (a return to the hand).</summary>
        internal static bool KeepsStolenMark(Entity entity) =>
            entity[StolenBy] != 0 && !(entity is Minion m && (m.IsDead || m.ToBeDestroyed)) && (entity.Zone == null || entity.Zone.Type != Zone.GRAVEYARD);

        /// <summary>
        /// TTN_330 Kologarn: "Whenever this attacks a minion, put it in your hand." The attacked minion leaves the board for the hand of
        /// Kologarn's controller as a card of that player (reset, as a minion returned to the hand), marked as stolen by this Kologarn.
        /// A full hand burns it. The attack then ends, the defender being gone (Attack.OnAttackTrigger).
        /// </summary>
        internal static void KologarnSteal(Game game, Minion kologarn, IEntity attacked)
        {
            if (!(attacked is Minion minion) || minion.Zone == null || minion.Zone != minion.Controller.BoardZone || minion.Untouchable) return;
            if (ShrineRules.InterceptLeave(minion)) return;
            var receiver = kologarn.Controller;
            var from = minion.Controller;
            // A card leaving the board is a hand entry (as a return to the hand); a transfer fact names only hand and deck moves.
            using var entry = game.Facts.HandEntry(minion, HistoryHandEntryKind.Other, Zone.PLAY);
            DarkGifts.RemoveForBackwardMove(minion, Zone.PLAY, Zone.HAND);
            minion.Zone.Remove(minion);
            minion.Reset();
            if (from != receiver) Transfer(minion, receiver);
            minion[StolenBy] = kologarn.Id;
            Generic.AddHandPhase(receiver, minion);
        }

        /// <summary>
        /// Kologarn's Deathrattle: "Move any in your hand to your opponent's." The cards this Kologarn stole that are in its
        /// controller's hand go, left to right, to the opponent's hand, keeping what they carry (a full hand burns the rest).
        /// </summary>
        internal static void KologarnReturn(Game game, Controller controller, IEntity kologarn)
        {
            var receiver = controller.Opponent;
            foreach (var card in controller.HandZone.Where(c => c[StolenBy] == kologarn.Id).OrderBy(c => c.ZonePosition).ToArray())
            {
                using var transfer = game.Facts.CardTransfer(card, controller.Id, Zone.HAND, kologarn);
                using var temporary = TemporaryRules.PreserveHandTransfer(card);
                controller.HandZone.RemoveForTrade(card);
                card.OngoingEffect?.Remove();
                game.AuraUpdate();
                Transfer(card, receiver);
                card[StolenBy] = 0;
                Generic.AddHandPhase(receiver, card);
            }
        }

        // ------------------------------------------------------------------------------------------------ batch X2

        /// <summary>Controller tag: the id of the minion a Celestial Aura last made 10/10 while it was its controller's only minion
        /// (0: none). Cleared when the player stops having exactly that one minion, so the stats are set again the next time.</summary>
        public const GameTag CelestialTarget = (GameTag)35994;

        /// <summary>Entity tags of a minion Repackage put in a Repackaged Box: the box's id and the minion's place in it (1, 2, ...).</summary>
        public const GameTag BoxedIn = (GameTag)35995, BoxedOrder = (GameTag)35996;

        /// <summary>The enchantment that marks a minion Celestial Aura set to 10/10; its script data keep the Attack and Health
        /// (before auras) the minion had.</summary>
        internal const string Celestial = "GDB_140e";

        /// <summary>
        /// GDB_140 Celestial Aura: "While you have exactly 1 minion in play, its Attack and Health are 10. Lasts 3 turns." Run at every
        /// aura update. hearthstone.wiki.gg: the stats are set to 10 once (damage stays: a damaged 4/2 becomes a 10/8), not kept at 10;
        /// they are no longer 10/10 once the player has two or more minions, and set again when the player is back to one. Leaving
        /// the 10/10 gives back the Attack and Health the minion had, with what changed them since (a buff after the set stays).
        /// </summary>
        internal static void CelestialRefresh(Game game)
        {
            CelestialRefresh(game.Player1);
            CelestialRefresh(game.Player2);
        }

        private static void CelestialRefresh(Controller player)
        {
            int remembered = player[CelestialTarget];
            Spell aura = player.SecretZone.Auras.FirstOrDefault(s => s.Card.Id == "GDB_140");
            if (aura == null && remembered == 0) return;
            Minion single = null;
            if (aura != null && player.BoardZone.CountInteractable(m => !m.IsDead) == 1)
                single = player.BoardZone.Interactable.First(m => !m.IsDead);
            if (remembered != 0 && single?.Id != remembered)
            {
                player[CelestialTarget] = 0;
                if (player.Game.IdEntityDic.TryGetValue(remembered, out var entity) && entity is Minion was) CelestialEnd(was);
            }
            if (single == null || player[CelestialTarget] == single.Id) return;
            player[CelestialTarget] = single.Id;
            int attack = single.AttackDamage - (single.AuraEffects?.ATK ?? 0), health = single.BaseHealth - (single.AuraEffects?.Health ?? 0);
            Generic.AddEnchantmentBlock(player.Game, Cards.FromId(Celestial), aura, single, attack, health);
            single.AttackDamage = 10;
            single.BaseHealth = 10;
        }

        /// <summary>The minion is no longer the 10/10 of Celestial Aura: it gets back its Attack and Health, the changes since kept.</summary>
        private static void CelestialEnd(Minion minion)
        {
            if (minion.Zone == null || minion.Zone.Type != Zone.PLAY || minion.AppliedEnchantments == null) return;
            var mark = minion.AppliedEnchantments.LastOrDefault(e => e.Card.Id == Celestial);
            if (mark == null) return;
            int attack = minion.AttackDamage - (minion.AuraEffects?.ATK ?? 0), health = minion.BaseHealth - (minion.AuraEffects?.Health ?? 0);
            minion.AttackDamage = attack - 10 + mark[GameTag.TAG_SCRIPT_DATA_NUM_1];
            minion.BaseHealth = health - 10 + mark[GameTag.TAG_SCRIPT_DATA_NUM_2];
            mark.Remove();
        }

        /// <summary>
        /// TOY_879 Repackage: "Stuff all minions into a 2-Cost Box, then shuffle it into the opponent's deck." hearthstone.wiki.gg: the
        /// minions are removed from the game (no Deathrattle). They go into the box, the caster's left to right and then the
        /// opponent's, out of play as any minion that leaves the board (reset); the box (TOY_879t, its script data the number of
        /// minions) is shuffled into the opponent's deck.
        /// </summary>
        internal static void Repackage(Game game, Controller controller, IEntity source)
        {
            var receiver = controller.Opponent;
            var box = Entity.FromCard(receiver, Cards.FromId("TOY_879t"), new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            int count = 0;
            foreach (var minion in controller.BoardZone.Interactable.Concat(receiver.BoardZone.Interactable).ToArray())
            {
                if (ShrineRules.InterceptLeave(minion)) continue;
                Generic.RemoveMinionFromGame(minion);
                minion[BoxedIn] = box.Id;
                minion[BoxedOrder] = ++count;
            }
            box[GameTag.TAG_SCRIPT_DATA_NUM_1] = count;
            Generic.ShuffleIntoDeck(receiver, source, box);
        }

        /// <summary>TOY_879t Repackaged Box: "Add the repackaged minions to your hand." In the order they went in; a full hand burns the rest.</summary>
        internal static void Unbox(Game game, Controller controller, IEntity box)
        {
            var boxed = game.Player1.SetasideZone.Concat(game.Player2.SetasideZone).Where(p => p[BoxedIn] == box.Id)
                .OrderBy(p => p[BoxedOrder]).ToArray();
            foreach (var card in boxed)
            {
                card.Zone?.Remove(card);
                card[BoxedIn] = 0;
                card[BoxedOrder] = 0;
                if (card.Controller != controller) Transfer(card, controller);
                using var entry = game.Facts.HandEntry(card, HistoryHandEntryKind.Other, Zone.REMOVEDFROMGAME);
                Generic.AddHandPhase(controller, card);
            }
        }

        /// <summary>MIS_916 Pro Gamer's three choices, in the order Rock, Paper, Scissors (each beats the one before it, Rock beats Scissors).</summary>
        internal static readonly string[] Roshambo = { "MIS_916a", "MIS_916b", "MIS_916c" };

        /// <summary>The enchantment that keeps the Pro Gamer player's choice (script data 1: 1 Rock, 2 Paper, 3 Scissors).</summary>
        internal const string RoshamboMark = "MIS_916e";

        /// <summary>
        /// MIS_916 Pro Gamer: the Battlecry's choice is kept on the Pro Gamer (MIS_916e) until the start of the opponent's turn, when
        /// the opponent chooses (hearthstone.wiki.gg; HSTopDecks: "If it's a tie, nothing happens"). A Battlecry another card copies
        /// makes both choices at random (wiki), at once.
        /// </summary>
        internal static void ProGamerPick(Game game, Controller controller, IEntity source, IPlayable chosen)
        {
            int mine = chosen == null ? -1 : Array.IndexOf(Roshambo, chosen.Card.Id);
            if (mine < 0) return;
            if (source.Card.Id != "MIS_916" || !(source is Minion gamer))
            {
                int theirs = game.Random.Next(Roshambo.Length);
                game.OnRandomHappened(true);
                RoshamboResult(controller, mine, theirs);
                return;
            }
            Generic.AddEnchantmentBlock(game, Cards.FromId(RoshamboMark), gamer, gamer, mine + 1);
        }

        /// <summary>The winner draws two cards; a tie does nothing.</summary>
        internal static void RoshamboResult(Controller challenger, int mine, int theirs)
        {
            if (mine == theirs || mine < 0 || theirs < 0) return;
            var winner = (mine - theirs + 3) % 3 == 1 ? challenger : challenger.Opponent;
            for (int i = 0; i < 2; i++) Generic.Draw(winner);
        }

        /// <summary>Controller tag: 1 + the Attack and Health the Demons of the player's Kil'jaeden portal have gained (0: no portal).</summary>
        public const GameTag PortalBonus = (GameTag)35997;

        /// <summary>Entity tag: a Demon the portal made (1).</summary>
        public const GameTag PortalDemon = (GameTag)35998;

        /// <summary>Enchantment tag (TOY_830e Stitched Toys): the asset id of the last minion of Dr. Stitchensew's chain, after the
        /// ones in script data 1 and 2 (0: none).</summary>
        public const GameTag StitchLast = (GameTag)35999;

        /// <summary>The portal's Demons' stat enchantment (script data: the Attack and Health gained).</summary>
        internal const string PortalBuff = "GDB_145e2";

        /// <summary>The portal is a deck of this many random Demons (hearthstone.wiki.gg).</summary>
        internal const int PortalSize = 30;

        /// <summary>
        /// GDB_145 Kil'jaeden: "Battlecry: Replace your deck with an endless portal of Demons. Each turn, they gain an additional
        /// +2/+2." hearthstone.wiki.gg: the deck is removed (not destroyed); the portal is a deck of 30 random Demons (any class or
        /// Neutral, never Kil'jaeden) that refills itself to 30 after each phase, every card not of the portal removed and the deck
        /// reshuffled; at the end of each of the player's turns (GDB_145e on the player) the Demons still in it gain +2/+2, and the
        /// ones it makes from then on come with all the gains. Another Kil'jaeden changes nothing.
        /// </summary>
        internal static void OpenPortal(Game game, Controller controller, IEntity source)
        {
            if (controller[PortalBonus] != 0) return;
            foreach (var card in controller.DeckZone.ToArray()) RemoveFromDeck(controller, card);
            controller[PortalBonus] = 1;
            Generic.AddEnchantmentBlock(game, Cards.FromId("GDB_145e"), (IPlayable)source, controller);
            RefillPortal(controller);
        }

        /// <summary>GDB_145e: at the end of the player's turn the Demons in the player's portal gain +2/+2.</summary>
        internal static void GrowPortal(Controller controller)
        {
            if (controller[PortalBonus] == 0) return;
            controller[PortalBonus] += 2;
            foreach (var card in controller.DeckZone.Where(c => c[PortalDemon] != 0).ToArray()) SetPortalBuff(controller, card);
        }

        /// <summary>The refill after a phase (the outermost death and aura cleanup), for each player whose deck is a portal.</summary>
        internal static void RefillPortals(Game game)
        {
            if (game.Player1[PortalBonus] != 0) RefillPortal(game.Player1);
            if (game.Player2[PortalBonus] != 0) RefillPortal(game.Player2);
        }

        /// <summary>King Togwaggle's deck swap takes the portal along.</summary>
        internal static void SwapPortals(Controller a, Controller b)
        {
            int bonus = a[PortalBonus];
            a[PortalBonus] = b[PortalBonus];
            b[PortalBonus] = bonus;
        }

        private static void RefillPortal(Controller controller)
        {
            var deck = controller.DeckZone;
            bool changed = false;
            foreach (var card in deck.Where(c => c[PortalDemon] == 0).ToArray()) { RemoveFromDeck(controller, card); changed = true; }
            if (deck.Count < PortalSize)
            {
                var kiljaeden = Cards.FromId("GDB_145");
                var pool = CardSets.Standard.Wave4M4CardsGen.PoolOf(controller.Hero, CardType.MINION, CardClass.INVALID,
                    c => c.IsRace(Race.DEMON) && !c.IsSameCardAs(kiljaeden));
                while (deck.Count < PortalSize && pool.Length > 0)
                {
                    var demon = Entity.FromCard(controller, CardSets.Standard.Wave4M4CardsGen.PickOne(controller.Game, pool),
                        new EntityData { [PortalDemon] = 1 });
                    if (!Generic.InsertIntoDeck(controller, demon, 0)) break;
                    SetPortalBuff(controller, demon);
                    changed = true;
                }
            }
            if (changed) deck.Shuffle();
        }

        private static void SetPortalBuff(Controller controller, IPlayable demon)
        {
            if (demon.AppliedEnchantments != null)
                foreach (var old in demon.AppliedEnchantments.Where(e => e.Card.Id == PortalBuff).ToArray()) old.Remove();
            int gained = controller[PortalBonus] - 1;
            if (gained > 0) Generic.AddEnchantmentBlock(controller.Game, Cards.FromId(PortalBuff), controller.Hero, demon, gained, gained);
        }

        /// <summary>A deck card leaves the game (not destroyed: nothing triggers), hidden: the client takes it out of the deck
        /// unseen (HIDE_ENTITY to REMOVEDFROMGAME; the tag setter would show a deck card that leaves for that zone).</summary>
        private static void RemoveFromDeck(Controller controller, IPlayable card)
        {
            controller.DeckZone.Remove(card);
            controller.SetasideZone.AddWithoutZoneTag(card);
            card.NativeTags[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
            if (controller.Game.History) controller.Game.PowerHistory.Add(PowerHistoryBuilder.HideEntity(card.Id, Zone.REMOVEDFROMGAME));
        }

        /// <summary>The card becomes the receiver's: controller, its enchantments and its Choose One options (as DarkBribe).</summary>
        internal static void Transfer(IPlayable card, Controller receiver)
        {
            card.Controller = receiver;
            card[GameTag.CONTROLLER] = receiver.PlayerId;
            if (card.AppliedEnchantments != null)
                foreach (var enchantment in card.AppliedEnchantments.ToArray())
                    enchantment.RebindController(receiver);
            if (card.ChooseOnePlayables != null)
                foreach (var option in card.ChooseOnePlayables)
                {
                    option.Zone?.Remove(option);
                    option.Controller = receiver;
                    option[GameTag.CONTROLLER] = receiver.PlayerId;
                    receiver.SetasideZone.Add(option);
                }
        }
    }
}
