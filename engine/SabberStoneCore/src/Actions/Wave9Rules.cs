using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Tasks;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 9 (facts/README.md, eleventh exception): the engine rules of the cards whose behaviour the owner supplied, each acting
    /// only when one of those cards is in the game: Zok Fogsnout's hero Attack gained this turn (ETC_386), The Ceaseless Expanse's count of
    /// cards drawn, played or destroyed (GDB_142), Climactic Necrotic Explosion's numbers raised by Corpses spent (ETC_210), the Molten
    /// Pick of ROCK (JAM_037t), the spells cast by the Magic Wisdomball (TOY_373t) and the Galaxy's Lens (GDB_136t), and Reno's bullets.
    /// The scripts are in <c>CardSets/Standard/Wave9CardsGen.cs</c>. No state of its own: what a rule needs is in entity tags.
    /// </summary>
    public static class Wave9Rules
    {
        /// <summary>Controller tags: the turn of <see cref="HeroAttackGained"/> and the Attack the hero gained in that turn.</summary>
        public const GameTag HeroAttackTurn = (GameTag)36010, HeroAttackThisTurn = (GameTag)36011;

        /// <summary>Game tag: cards destroyed in a hand or a deck (Wave4M13CardsGen.DestroyCard) while a Ceaseless Expanse is in the game.</summary>
        public const GameTag CardsDestroyed = (GameTag)36012;

        /// <summary>Entity tag of Game Master Nemsy: the id of the Demon her Battlecry drew (0: none).</summary>
        public const GameTag NemsyLink = (GameTag)36015;

        /// <summary>Entity tag of a Rhythm and Roots objective (ETC_387t): 1 when it summons Giants (Giant's Dance), 0 for Ancients.</summary>
        public const GameTag RootsGiants = (GameTag)36013;

        /// <summary>TAG_SCRIPT_DATA_NUM_3 and _4 (the client's {2} and {3}; NativeMatch's wire allow list names them).</summary>
        public const GameTag ScriptData3 = (GameTag)2889, ScriptData4 = (GameTag)2919;

        /// <summary>The wave's private tags (36010 to 36015): NativeMatch never sends them.</summary>
        public static bool IsInternalTag(GameTag tag) => (int)tag >= 36010 && (int)tag <= 36015;

        /// <summary>The tags that tell an opponent what the player knows alone: Rhythm and Roots' option, the Demon Nemsy drew.</summary>
        public static bool IsPrivateTag(GameTag tag) => tag == RootsGiants || tag == NemsyLink;

        /// <summary>Rhythm and Roots (Choose One, Secretly) and its objective: the opponent sees neither the option nor its countdown.</summary>
        public const string SecretChoice = "ETC_387", SecretObjective = "ETC_387t";

        /// <summary>The objective's countdown tags, which differ by option (2 turns or 4).</summary>
        public static bool IsCountdownTag(GameTag tag) =>
            tag == GameTag.QUEST_PROGRESS || tag == GameTag.QUEST_PROGRESS_TOTAL || tag == GameTag.TAG_SCRIPT_DATA_NUM_1;

        /// <summary>The countdown an opponent is shown: the objective as installed (0 of 2, "2"), whichever option was chosen.</summary>
        public static int PublicCountdown(GameTag tag) => tag == GameTag.QUEST_PROGRESS ? 0 : 2;

        /// <summary>
        /// A viewer's fair view (the bot's search): the opponent's private tags are dropped, and an opponent's Rhythm and Roots objective that
        /// has not yet passed 2 turns shows the Ancients' countdown (after that, the option is public: the Ancients would have come).
        /// </summary>
        public static void RedactForViewer(Game view, int viewerPlayerId)
        {
            foreach (var player in new[] { view.Player1, view.Player2 })
            {
                if (player.PlayerId == viewerPlayerId) continue;
                foreach (var entity in player.HandZone.Cast<IPlayable>().Concat(player.BoardZone).Concat(player.GraveyardZone).Concat(player.SetasideZone))
                    if (entity[NemsyLink] != 0) entity[NemsyLink] = 0;
                var roots = Cards.FromId(SecretObjective);
                foreach (var objective in player.SecretZone.Where(s => s.Card.IsSameCardAs(roots)).ToArray())
                {
                    int progress = objective[GameTag.QUEST_PROGRESS];
                    if (progress >= 2) continue;
                    objective[RootsGiants] = 0;
                    objective[GameTag.QUEST_PROGRESS_TOTAL] = 2;
                    objective[GameTag.TAG_SCRIPT_DATA_NUM_1] = 2 - progress;
                }
            }
        }

        private static bool Tracks(Game game, string id) => game.HistoryFacts.HasConsumer(id);

        // ------------------------------------------------------------------------------------------------ Zok Fogsnout
        /// <summary>HeroAttackRules.Enchanted: the hero gained Attack (an enchantment); counted for the turn while a Zok is in the game.</summary>
        internal static void HeroAttackGained(Hero hero, int amount)
        {
            var controller = hero.Controller;
            if (amount <= 0 || controller == null || !Tracks(controller.Game, "ETC_386")) return;
            if (controller[HeroAttackTurn] != controller.Game.Turn)
            {
                controller[HeroAttackTurn] = controller.Game.Turn;
                controller[HeroAttackThisTurn] = 0;
            }
            controller[HeroAttackThisTurn] += amount;
        }

        /// <summary>The Attack the controller's hero gained this turn (enchantments on the hero).</summary>
        internal static int AttackGainedThisTurn(Controller controller) =>
            controller[HeroAttackTurn] == controller.Game.Turn ? controller[HeroAttackThisTurn] : 0;

        /// <summary>The Armor the controller's hero gained this turn (the history's Armor gains).</summary>
        internal static int ArmorGainedThisTurn(Controller controller)
        {
            var history = controller.Game.HistoryFacts.Query;
            return history.ArmorGains(history.ThisTurn).Where(f => f.ControllerId == controller.Id).Sum(f => f.Amount);
        }

        // ------------------------------------------------------------------------------------------------ The Ceaseless Expanse
        /// <summary>Wave4M13CardsGen.DestroyCard: a card of a hand or a deck was destroyed.</summary>
        internal static void CardDestroyed(Game game)
        {
            if (Tracks(game, "GDB_142")) game[CardsDestroyed]++;
        }

        /// <summary>
        /// GDB_142: "Costs (1) less for each time a card was drawn, played, or destroyed." Both players, since the game started: cards
        /// drawn, cards played, minions that died, weapons and Locations destroyed (in a graveyard), cards burned by a full hand and cards
        /// destroyed in a hand or a deck.
        /// </summary>
        internal static int CeaselessCount(IPlayable p)
        {
            var game = p.Game;
            var history = game.HistoryFacts.Query;
            int drawn = history.HandEntries().Count(f => f.EntryKind == HistoryHandEntryKind.Draw || f.EntryKind == HistoryHandEntryKind.TurnStartDraw);
            int played = history.Plays().Count();
            int died = history.Deaths().Count() + history.Burns().Count();
            int broken = game.Player1.GraveyardZone.Concat(game.Player2.GraveyardZone).Count(e => e.Card.Type == CardType.WEAPON || e.Card.Type == CardType.LOCATION);
            return drawn + played + died + broken + game[CardsDestroyed];
        }

        // ------------------------------------------------------------------------------------------------ Climactic Necrotic Explosion
        /// <summary>
        /// CorpseRules.TrySpend: each Corpse the player spends raises one of the four numbers of each of the player's Climactic Necrotic
        /// Explosions in the hand or the deck by 1, at random (damage, number of Souls up to 7, Soul Attack, Soul Health).
        /// </summary>
        internal static void CorpsesSpent(Controller controller, int amount)
        {
            if (amount <= 0) return;
            var explosion = Cards.FromId("ETC_210");
            var cards = controller.HandZone.Concat(controller.DeckZone).Where(c => c.Card.IsSameCardAs(explosion)).ToArray();
            if (cards.Length == 0) return;
            var game = controller.Game;
            foreach (var card in cards)
                for (int i = 0; i < amount; i++)
                {
                    var numbers = new List<GameTag> { GameTag.TAG_SCRIPT_DATA_NUM_1, ScriptData3, ScriptData4 };
                    if (card[GameTag.TAG_SCRIPT_DATA_NUM_2] < 7) numbers.Insert(1, GameTag.TAG_SCRIPT_DATA_NUM_2);
                    game.OnRandomHappened(true);
                    var tag = numbers[game.Random.Next(numbers.Count)];
                    card[tag] = card[tag] + 1;
                }
        }

        // ------------------------------------------------------------------------------------------------ the Molten Pick of ROCK
        /// <summary>
        /// JAM_037t at the end of its holder's turn: a holder who spent all their Mana gives it to the opponent with +2 damage (to a full
        /// hand it is gone and nothing happens); otherwise it explodes for its damage (script data 1) to its holder's hero and is gone.
        /// </summary>
        internal static void MoltenPick(Game game, Controller holder, IPlayable pick)
        {
            if (pick.Zone != holder.HandZone || game.CurrentPlayer != holder) return;
            var receiver = holder.Opponent;
            if (holder.RemainingMana == 0)
            {
                if (receiver.HandZone.IsFull) { Discard(holder, pick); return; }
                using (game.Facts.CardTransfer(pick, holder.Id, Zone.HAND, pick))
                using (TemporaryRules.PreserveHandTransfer(pick))
                {
                    holder.HandZone.RemoveForTrade(pick);
                    pick.ActivatedTrigger?.Remove();
                    Wave8Rules.Transfer(pick, receiver);
                    pick[GameTag.TAG_SCRIPT_DATA_NUM_1] = pick[GameTag.TAG_SCRIPT_DATA_NUM_1] + 2;
                    Generic.AddHandPhase(receiver, pick);
                }
                return;
            }
            int damage = pick[GameTag.TAG_SCRIPT_DATA_NUM_1];
            Discard(holder, pick);
            Generic.DamageCharFunc(pick, holder.Hero, damage, false);
        }

        private static void Discard(Controller holder, IPlayable pick)
        {
            holder.HandZone.Remove(pick);
            pick.ActivatedTrigger?.Remove();
            holder.GraveyardZone.Add(pick);
        }

        // ------------------------------------------------------------------------------------------------ casting a known spell
        /// <summary>
        /// Casts a new copy of the card as the caster (Magic Wisdomball, the Galaxy's Lens), its target chosen at random among the legal
        /// ones the filter allows (Choose One: a random option; a choice it opens is answered at random, as Yogg-Saron's casts).
        /// </summary>
        internal static void CastCard(Game game, Controller caster, IEntity source, Card card, Func<ICharacter, bool> allowed = null)
        {
            if (card == null) return;
            var spell = (Spell)Entity.FromCard(caster, card, new EntityData { [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id });
            var rnd = game.Random;
            int option = 0;
            ICharacter chosen;
            if (spell.ChooseOne)
            {
                option = rnd.Next(1, spell.ChooseOnePlayables.Length + 1);
                var profile = Generic.SpellTargetingProfile(spell, option);
                var legal = profile.ValidPlayTargets.Where(profile.IsValidPlayTarget).Where(t => allowed == null || allowed(t)).ToList();
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                if (chosen != null) spell.CardTarget = chosen.Id;
            }
            else
            {
                var legal = spell.ValidPlayTargets.Where(t => allowed == null || allowed(t)).ToList();
                chosen = legal.Count == 0 ? null : legal[rnd.Next(legal.Count)];
                option = spell.IsSecret && caster.SecretZone.IsFull ? 0 : rnd.Next(1, 3);
            }
            game.OnRandomHappened(true);
            Choice savedChoice = caster.Choice;
            caster.Choice = null;
            game.TaskQueue.StartEvent();
            Generic.CastSpell.Invoke(caster, game, spell, chosen, option);
            game.DeathProcessingAndAuraUpdate();
            game.TaskQueue.EndEvent();
            while (caster.Choice != null)
            {
                game.TaskQueue.StartEvent();
                Generic.ChoicePick.Invoke(caster, game, caster.Choice.Choices.Choose(game.Random));
                game.ProcessTasks();
                game.TaskQueue.EndEvent();
                game.DeathProcessingAndAuraUpdate();
            }
            caster.Choice = savedChoice;
        }

        /// <summary>
        /// TOY_373t Magic Wisdomball's ten helpful Mage spells (the owner's list; the unmarked versions are the original rows). The list's
        /// "Frostbite" is Frostbolt (the owner's correction of 2026-12-02), the original CS2_024.
        /// </summary>
        internal static readonly string[] WisdomballSpells =
            { "EX1_277", "CS2_027", "CS2_024", "CS2_023", "EX1_287", "EX1_289", "CS2_029", "CS2_022", "CS2_028", "CS2_032" };

        private static bool Enemy(Controller caster, ICharacter t) => t.Controller != caster;

        /// <summary>
        /// Whether a Wisdomball spell has a valid target now (the owner's ruling): a spell that needs a target, an enemy one; a spell that
        /// hits enemy minions (Blizzard, Flamestrike), an enemy minion; Mirror Image, a free board slot; a Secret, one not already active
        /// and room in the Secret zone; any other spell (Arcane Missiles, Arcane Intellect) always.
        /// </summary>
        internal static bool HasValidTarget(Controller caster, Card card)
        {
            switch (card.Id)
            {
                case "CS2_028": case "CS2_032": return caster.Opponent.BoardZone.Any(m => !m.Untouchable && !m.IsDead);
                case "CS2_027": return !caster.BoardZone.IsFull;
            }
            if (card.IsSecret) return !caster.SecretZone.IsFull && !caster.SecretZone.Any(s => s.Card.IsSameCardAs(card));
            if (card.TargetingType == TargetingType.None) return true;
            return card.GetValidPlayTargets(caster).Any(t => Enemy(caster, t));
        }

        /// <summary>TOY_373t at the end of its owner's turn: a random spell of the ten that has a valid target is cast; the weapon loses 1 Durability.</summary>
        internal static void Wisdomball(Game game, Controller controller, IEntity weapon)
        {
            var spells = WisdomballSpells.Select(Cards.FromId).Where(c => c != null && HasValidTarget(controller, c)).ToList();
            var pick = CardSets.Standard.Wave4M4CardsGen.PickOne(game, spells);
            if (pick != null) CastCard(game, controller, weapon, pick, t => Enemy(controller, t));
            if (controller.Hero.Weapon == weapon) CardSets.Standard.Wave4M5CardsGen.LoseDurability(game, controller, weapon);
        }

        // ------------------------------------------------------------------------------------------------ Reno, Lone Ranger
        /// <summary>Reno's Handcannon (WW_0700p) and its seven magic bullets (WW_0700p1..p7).</summary>
        internal static readonly string[] Bullets = { "WW_0700p1", "WW_0700p2", "WW_0700p3", "WW_0700p4", "WW_0700p5", "WW_0700p6", "WW_0700p7" };

        /// <summary>The family a rotating Hero Power swaps within at the start of its owner's turn (null: not Reno's).</summary>
        internal static string[] BulletFamily(string id) => id == "WW_0700p" || Array.IndexOf(Bullets, id) >= 0 ? Bullets : null;

        // ------------------------------------------------------------------------------------------------ the Plagues
        /// <summary>The three Plagues (Blood, Unholy, Frost).</summary>
        internal static readonly string[] Plagues = { "TTN_450t", "TTN_450t2", "TTN_450t3" };

        /// <summary>Controller tag: the Plagues the player's cards have shuffled into the enemy deck this game (Chained Guardian).</summary>
        public const GameTag PlaguesShuffled = (GameTag)36014;

        /// <summary>The player-enchantment of Helya ("Diseases are unending.") on the player whose drawn Plagues come back.</summary>
        internal const string Unending = "TTN_850e1";

        /// <summary>The player's card shuffles the Plague into the opponent's deck (a card of the opponent, created by the source).</summary>
        internal static void ShufflePlague(Game game, Controller controller, IEntity source, string plagueId)
        {
            var receiver = controller.Opponent;
            var plague = Entity.FromCard(receiver, Cards.FromId(plagueId), new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            if (Generic.ShuffleIntoDeck(receiver, source, plague)) controller[PlaguesShuffled] += 1;
        }

        /// <summary>A random one of the three Plagues into the opponent's deck.</summary>
        internal static void ShuffleRandomPlague(Game game, Controller controller, IEntity source) =>
            ShufflePlague(game, controller, source, CardSets.Standard.Wave4M4CardsGen.PickOne(game, Plagues));

        /// <summary>A Plague cast when drawn by a player under Helya's rule is shuffled back into that player's deck (a new copy).</summary>
        internal static void PlagueEnds(Game game, Controller drawer, IEntity plague)
        {
            if (drawer.AppliedEnchantments?.Any(e => e.Card.Id == Unending) != true) return;
            var again = Entity.FromCard(drawer, plague.Card, new EntityData
            {
                [GameTag.CREATOR] = plague[GameTag.CREATOR], [GameTag.DISPLAYED_CREATOR] = plague[GameTag.DISPLAYED_CREATOR]
            });
            Generic.ShuffleIntoDeck(drawer, plague, again);
        }

        // ------------------------------------------------------------------------------------------------ the Galaxy's Lens
        /// <summary>The Galaxy's Lens holds the asset id of the spell it absorbed in script data 1 (the client's {0}; 0: none yet).</summary>
        internal const string Lens = "GDB_136t";

        /// <summary>A Lens can be used only when one of the controller's Lenses has absorbed a spell (the activation rule sees no Location).</summary>
        internal static bool LensReady(Controller controller, IPlayable target) =>
            controller.BoardZone.Slots.Any(s => s.Card.Id == Lens && s[GameTag.TAG_SCRIPT_DATA_NUM_1] != 0);
    }
}
