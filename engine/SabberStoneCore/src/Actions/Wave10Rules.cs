using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;
using SabberStoneCore.Model.Zones;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Cards wave 10 (facts/README.md, twelfth exception): the engine rules of the cards whose behaviour the owner supplied on
    /// 2026-12-02, each acting only when one of those cards is in the game: Narain Soothfancy's Fortunes (VAC_420), Sanc'Azel's minion and
    /// Location forms (VAC_923). The scripts are in <c>CardSets/Standard/Wave10CardsGen.cs</c>. No state of its own: what a rule needs is
    /// in entity and game tags.
    /// </summary>
    public static class Wave10Rules
    {
        /// <summary>Entity tag: 1 on a Fortune in the hand (Narain Soothfancy). Game tag <see cref="FortuneGame"/>: 1 once a Fortune exists.</summary>
        public const GameTag Fortune = (GameTag)36020, FortuneGame = (GameTag)36021;

        /// <summary>Entity tag of Sanc'Azel (both forms): the turn its Location form was last used (0: never).</summary>
        public const GameTag SancUsedTurn = (GameTag)36022;

        /// <summary>The wave's private tags (36020 to 36039): NativeMatch never sends them.</summary>
        public static bool IsInternalTag(GameTag tag) => (int)tag >= 36020 && (int)tag <= 36039;

        // ------------------------------------------------------------------------------------------------ Narain Soothfancy
        /// <summary>What an empty deck's Fortune shows (the owner's notes: a Wisp).</summary>
        public const string Wisp = "CS2_231";

        /// <summary>The card a Fortune of the controller is: a copy of the deck's top card, a Wisp for an empty deck, null when the top
        /// card is hidden (a fair view's masked deck: the Fortune keeps what its owner was shown).</summary>
        private static Card FortuneCard(Controller controller)
        {
            if (controller.DeckZone.IsEmpty) return Cards.FromId(Wisp);
            var top = controller.DeckZone.TopCard;
            return top is Unknown ? null : top.Card;
        }

        /// <summary>VAC_420's Battlecry: a Fortune to the hand (a copy of the deck's top card that follows it while held).</summary>
        internal static IPlayable GiveFortune(Controller controller, IEntity source)
        {
            if (controller.HandZone.IsFull) return null;
            var card = FortuneCard(controller) ?? Cards.FromId(Wisp);
            var fortune = Entity.FromCard(controller, card, new EntityData
            {
                [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id, [Fortune] = 1
            });
            controller.Game[FortuneGame] = 1;
            Generic.AddHandPhase.Invoke(controller, fortune);
            return fortune;
        }

        /// <summary>
        /// Game.AuraUpdate (only in a game that had a Fortune): each Fortune in a hand becomes the card its owner's deck now has on top
        /// (a draw, a shuffle, a card put on top), a Wisp when the deck is empty; a Fortune that left the hand is an ordinary card.
        /// A fair view (a projected history) never refreshes them: its deck order is masked, and the Fortune keeps what the real game
        /// showed its owner.
        /// </summary>
        internal static void AuraRefresh(Game game)
        {
            RefreshFortunes(game);
            RefreshStudents(game);
        }

        internal static void RefreshFortunes(Game game)
        {
            if (game[FortuneGame] == 0 || game.HistoryFacts.IsProjected) return;
            foreach (var player in new[] { game.Player1, game.Player2 })
            {
                if (!player.HandZone.Any(p => p[Fortune] != 0)) continue;
                var card = FortuneCard(player);
                if (card == null) continue;
                foreach (var held in player.HandZone.ToArray())
                    if (held[Fortune] != 0 && held.Card != card && held.Zone == player.HandZone)
                        Generic.ChangeEntity(player, held, card, removeEnchantments: true);
            }
            foreach (var entity in game.IdEntityDic.Values.ToArray())
                if (entity is IPlayable p && p[Fortune] != 0 && !(p.Zone is HandZone)) p[Fortune] = 0;
        }

        // ------------------------------------------------------------------------------------------------ Sanc'Azel
        public const string SancMinion = "VAC_923", SancLocation = "VAC_923t", SancBuff = "VAC_923e2";

        /// <summary>
        /// VAC_923 "After this attacks, turn into a location": the Location takes the minion's place with Durability = its Health and a
        /// buff of its Attack (script data 1, "+@ Attack"); a Location form already used this turn comes back closed (the owner's notes).
        /// </summary>
        internal static void SancToLocation(Game game, Minion minion)
        {
            var controller = minion.Controller;
            if (minion.Zone != controller.BoardZone || minion.IsDead || minion.ToBeDestroyed || minion.Health <= 0) return;
            int attack = minion.AttackDamage, health = minion.Health, used = minion[SancUsedTurn], position = minion.ZonePosition;
            Generic.RemoveMinionFromGame(minion);
            var location = (BoardObject)Entity.FromCard(controller, Cards.FromId(SancLocation), new EntityData
            {
                [SancUsedTurn] = used
            });
            Generic.PlayLocation(controller, game, location, Math.Min(position, controller.BoardZone.SlotCount), automatic: true);
            if (location.Zone != controller.BoardZone) return;
            location[GameTag.HEALTH] = health;
            location[GameTag.TAG_SCRIPT_DATA_NUM_1] = attack;
            if (used != 0 && used == game.Turn)
            {
                location.IsExhausted = true;
                location[GameTag.EXHAUSTED] = 1; // closed for this turn only (the owner's notes): it opens at the owner's next turn
            }
        }

        /// <summary>
        /// LocationRules.Complete, after a use of VAC_923t has spent its charge: "Turn back into a minion": Attack = the buff, Health = the
        /// Durability left. The last charge destroys the Location (no minion of 0 Health).
        /// </summary>
        internal static void SancToMinion(BoardObject location)
        {
            var controller = location.Controller;
            var game = controller.Game;
            if (location.Zone != controller.BoardZone || location.ToBeDestroyed || location.Durability <= 0) return;
            int attack = location[GameTag.TAG_SCRIPT_DATA_NUM_1], health = location.Durability, position = location.ZonePosition;
            controller.BoardZone.Remove(location);
            if (game.History)
            {
                location[GameTag.ZONE_POSITION] = 0;
                game.PowerHistory.Add(PowerHistoryBuilder.TagChange(location.Id, GameTag.ZONE_POSITION, 0));
                game.PowerHistory.Add(PowerHistoryBuilder.HideEntity(location.Id, Zone.REMOVEDFROMGAME));
            }
            controller.SetasideZone.AddWithoutZoneTag(location);
            location[GameTag.ZONE] = (int)Zone.REMOVEDFROMGAME;
            var minion = (Minion)Entity.FromCard(controller, Cards.FromId(SancMinion), new EntityData
            {
                [SancUsedTurn] = location[SancUsedTurn]
            });
            controller.BoardZone.Add(minion, Math.Min(position, controller.BoardZone.SlotCount));
            minion[GameTag.ATK] = attack;
            minion[GameTag.HEALTH] = health;
        }

        // ------------------------------------------------------------------------------------------------ Uluu, the Everdrifter
        /// <summary>GDB_854's dbf: Playable.ChooseOne reads it (a Uluu with its two choices is a Choose One card).</summary>
        public const int UluuDbf = 110940;

        /// <summary>Choose One cards whose choices transform the card itself, and Fatespinner: never Uluu's (the owner's notes).</summary>
        private static readonly HashSet<string> UluuExcluded = new HashSet<string>(StringComparer.Ordinal)
        {
            "Druid of the Claw", "Druid of the Saber", "Druid of the Flame", "Druid of the Swarm", "Druid of the Reef", "Druid of the Scythe",
            "Shellshifter", "Shan'do Wildclaw", "Wardruid Loti", "Fatespinner"
        };

        private static bool NeedsTarget(Card option) => option.RequiresTarget || option.RequiresTargetIfAvailable || option.MustHaveTargetToPlay;

        /// <summary>The choices Uluu can gain in the game's format: the options of the collectible Choose One cards legal in it, each once
        /// (one card per identity, so a Classic copy does not add its original's options a second time).</summary>
        internal static List<Card> UluuPool(Game game) => Cards.All
            .Where(c => c.Collectible && c.ChooseOne && c.Implemented && !UluuExcluded.Contains(c.Name) && Cards.IsFormatLegal(c, game.FormatType))
            .OrderBy(c => c.Id, StringComparer.Ordinal).GroupBy(c => c.Identity).Select(g => g.First())
            .SelectMany(Loader.ChooseOneOptions.Resolve).Where(o => o != null && o.Implemented)
            .GroupBy(o => o.Id, StringComparer.Ordinal).Select(g => g.First()).OrderBy(o => o.Id, StringComparer.Ordinal).ToList();

        /// <summary>
        /// GDB_854 "Each turn this is in your hand, gain two random Choose One choices": at the start of its owner's turn in the hand, two
        /// different random choices (never two that both need a target) replace the ones it had; the card shows their texts
        /// (MODULAR_ENTITY_PART_1/2, the choices' dbfs) and plays as a Choose One card of them.
        /// </summary>
        internal static void UluuShift(Game game, IPlayable uluu)
        {
            var controller = uluu.Controller;
            if (uluu.Zone != controller.HandZone) return;
            var pool = UluuPool(game);
            if (pool.Count < 2) return;
            var first = pool[game.Random.Next(pool.Count)];
            var rest = pool.Where(o => o != first && !(NeedsTarget(first) && NeedsTarget(o))).ToList();
            if (rest.Count == 0) return;
            var second = rest[game.Random.Next(rest.Count)];
            var data = Loader.ChooseOneOptions.OptionData(controller, uluu.Id, uluu.Card);
            uluu.ChooseOnePlayables = new[]
            {
                Entity.FromCard(controller, first, new EntityData(data), controller.SetasideZone),
                Entity.FromCard(controller, second, new EntityData(data), controller.SetasideZone)
            };
            uluu[GameTag.MODULAR_ENTITY_PART_1] = first.AssetId;
            uluu[GameTag.MODULAR_ENTITY_PART_2] = second.AssetId;
        }

        // ------------------------------------------------------------------------------------------------ Eyestalk of C'Thun
        public const string Eyestalk = "WON_144";

        /// <summary>The C'Thun group's generation tag (3633: the C'Thun cards and Eyestalk of C'Thun carry it).</summary>
        public const GameTag CthunGroupTag = (GameTag)3633;

        /// <summary>The Whispers of the Old Gods rows of the group whose base rows predate tag 3633 (the current data tags them all):
        /// C'Thun, Klaxxi Amber-Weaver, C'Thun's Chosen, Twilight Geomancer, Dark Arakkoa, Usher of Souls, Crazed Worshipper, Hooded
        /// Acolyte and Skeram Cultist.</summary>
        private static readonly HashSet<string> CthunUntagged = new HashSet<string>(StringComparer.Ordinal)
            { "OG_280", "OG_188", "OG_283", "OG_284", "OG_293", "OG_302", "OG_321", "OG_334", "OG_339" };

        /// <summary>The C'Thun group (the owner's notes): the cards that carry tag 3633, and the OG rows of the group without it.</summary>
        public static bool InCthunGroup(Card card) => card != null && (card[CthunGroupTag] != 0 || CthunUntagged.Contains(card.Id));

        /// <summary>True when one of the player's starting deck cards is of the C'Thun group.</summary>
        public static bool StartedWithCthun(Controller controller) => controller != null && controller.DeckCards.Exists(InCthunGroup);

        /// <summary>
        /// The owner's rule (as retail's Invoke rule, InvokeRules.Generatable): constructed random generation yields a card of the C'Thun
        /// group only for a player whose deck started with one. The frozen legacy lists (Dungeon Run, replays) are not filtered.
        /// </summary>
        public static bool CthunGeneratable(Card card, bool startedWithCthun) => startedWithCthun || !InCthunGroup(card);

        /// <summary>C'Thun (OG_280 and its Caverns of Time copy WON_135).</summary>
        internal static bool IsCthun(Card card) => card.Id == "OG_280" || card.Id == "WON_135";

        private static bool IsRitualBuff(Card enchantment) => enchantment.Id == "OG_281e" || enchantment.Id == "OG_282e" || enchantment.Id == "OG_284e";

        private static IEnumerable<IPlayable> Eyestalks(Controller controller) =>
            controller.BoardZone.Where(m => m.Card.Id == Eyestalk && !m.IsSilenced).Cast<IPlayable>()
                .Concat(controller.HandZone.Where(p => p.Card.Id == Eyestalk))
                .Concat(controller.DeckZone.Where(p => p.Card.Id == Eyestalk)).ToArray();

        /// <summary>Whenever the player's C'Thun gains Attack or Health, each Eyestalk gains as much, wherever it is (OG_282e, +num1/+num2).</summary>
        internal static void EyestalksGain(Game game, Controller controller, IPlayable creator, int attack, int health)
        {
            if (attack <= 0 && health <= 0 || controller == null) return;
            var devotion = Cards.FromId("OG_282e");
            foreach (var eyestalk in Eyestalks(controller))
                Generic.AddEnchantmentBlock(game, devotion, creator, eyestalk, Math.Max(0, attack), Math.Max(0, health));
        }

        /// <summary>RitualTask: a "Give your C'Thun ... (wherever it is)" buff (+amount/+amount, or Blade of C'Thun's stats).</summary>
        internal static void RitualGain(Game game, Controller controller, IPlayable creator, int attack, int health)
        {
            if (controller.HandZone.Any(p => p.Card.Id == Eyestalk) || controller.BoardZone.Any(m => m.Card.Id == Eyestalk)
                || controller.DeckZone.Any(p => p.Card.Id == Eyestalk))
                EyestalksGain(game, controller, creator, attack, health);
        }

        /// <summary>Generic.AddEnchantmentBlock: a plain buff (not a ritual's) raised the stats of a C'Thun in play.</summary>
        internal static void CthunEnchanted(Game game, Card enchantment, IPlayable creator, Minion cthun, int attackBefore, int healthBefore)
        {
            if (IsRitualBuff(enchantment) || cthun.Zone?.Type != Zone.PLAY) return;
            var controller = cthun.Controller;
            if (!Eyestalks(controller).Any()) return;
            EyestalksGain(game, controller, creator, cthun.AttackDamage - attackBefore, cthun.BaseHealth - healthBefore);
        }

        // ------------------------------------------------------------------------------------------------ Transfer Student
        public const string TransferBase = "SCH_199";

        /// <summary>Entity tags of a Transfer Student: the forms seen in its current cycle (bit i: TransferForms[i]; 0-30 and 31-37).
        /// Game tag <see cref="TransferGame"/>: 1 once a Transfer Student entered a hand.</summary>
        public const GameTag TransferSeenLo = (GameTag)36023, TransferSeenHi = (GameTag)36024, TransferGame = (GameTag)36025;

        /// <summary>Transfer Student's board forms: the data's variant rows (SCH_199t*, not the Corrupted form or the enchantments), ordinal.</summary>
        public static readonly IReadOnlyList<string> TransferForms = Array.AsReadOnly(new[]
        {
            "SCH_199t", "SCH_199t10", "SCH_199t11", "SCH_199t12", "SCH_199t13", "SCH_199t14", "SCH_199t15", "SCH_199t16", "SCH_199t17",
            "SCH_199t18", "SCH_199t19", "SCH_199t2", "SCH_199t20", "SCH_199t21", "SCH_199t22", "SCH_199t23", "SCH_199t24", "SCH_199t25",
            "SCH_199t26", "SCH_199t27", "SCH_199t28", "SCH_199t29", "SCH_199t3", "SCH_199t30", "SCH_199t31", "SCH_199t32", "SCH_199t33",
            "SCH_199t34", "SCH_199t35", "SCH_199t36", "SCH_199t37", "SCH_199t38", "SCH_199t4", "SCH_199t5", "SCH_199t6", "SCH_199t7",
            "SCH_199t8", "SCH_199t9"
        });

        private static bool Seen(IPlayable p, int i) => i < 31 ? (p[TransferSeenLo] >> i & 1) != 0 : (p[TransferSeenHi] >> (i - 31) & 1) != 0;

        private static void MarkSeen(IPlayable p, int i)
        {
            if (i < 31) p[TransferSeenLo] = p[TransferSeenLo] | 1 << i;
            else p[TransferSeenHi] = p[TransferSeenHi] | 1 << (i - 31);
        }

        /// <summary>SCH_199's hand entry: the game starts reading its Transfer Students (Game.AuraUpdate turns it into its first form).</summary>
        internal static void StudentEntered(IPlayable student) => student.Game[TransferGame] = 1;

        /// <summary>
        /// A viewer's fair view (the bot's search): the game tag <see cref="TransferGame"/> would tell the viewer that the opponent drew a
        /// Transfer Student. It is dropped: every Transfer Student already in a hand has its first form (Game.AuraUpdate), and one the
        /// view's own simulation puts in a hand sets it again (StudentEntered).
        /// </summary>
        public static void RedactForViewer(Game view)
        {
            if (view[TransferGame] != 0) view[TransferGame] = 0;
        }

        /// <summary>Game.AuraUpdate (only in a game that had a Transfer Student in a hand): a Transfer Student that entered a hand as its
        /// printed card becomes its first form (the first variant row; the owner's rule's starting effect), seen in its first cycle.</summary>
        private static void RefreshStudents(Game game)
        {
            if (game[TransferGame] == 0) return;
            foreach (var player in new[] { game.Player1, game.Player2 })
                foreach (var held in player.HandZone.ToArray())
                    if (held.Card.Id == TransferBase && held.Zone == player.HandZone)
                    {
                        Generic.ChangeEntity(player, held, Cards.FromId(TransferForms[0]), removeEnchantments: false);
                        MarkSeen(held, 0);
                    }
        }

        /// <summary>
        /// The owner's rule (not retail): at the start of each of its owner's turns in the hand, a Transfer Student turns into a random one
        /// of its forms it has not been in this cycle (the game's seeded random); once every form has been seen a new cycle starts from the
        /// current form. Each card keeps its own cycle (entity tags). Outside the hand it keeps its form.
        /// </summary>
        internal static void StudentRotates(Game game, IPlayable student)
        {
            var controller = student.Controller;
            if (student.Zone != controller.HandZone) return;
            int current = -1;
            for (int i = 0; i < TransferForms.Count; i++) if (TransferForms[i] == student.Card.Id) current = i;
            var unseen = Enumerable.Range(0, TransferForms.Count).Where(i => !Seen(student, i)).ToList();
            if (unseen.Count == 0 || unseen.Count == 1 && unseen[0] == current)
            {
                student[TransferSeenLo] = 0;
                student[TransferSeenHi] = 0;
                if (current >= 0) MarkSeen(student, current);
                unseen = Enumerable.Range(0, TransferForms.Count).Where(i => i != current).ToList();
            }
            int pick = unseen[game.Random.Next(unseen.Count)];
            Generic.ChangeEntity(controller, student, Cards.FromId(TransferForms[pick]), removeEnchantments: false);
            MarkSeen(student, pick);
        }

        /// <summary>The Ranked spells (Rank 1 of RankRules' families), the Karazhan Portals and the Uldum Plagues.</summary>
        internal static readonly IReadOnlyList<string> RankedSpells = Array.AsReadOnly(new[]
            { "ONY_016", "BAR_034", "BAR_044", "BAR_305", "BAR_314", "BAR_319", "BAR_536", "BAR_842", "BAR_880", "BAR_891", "BAR_914" });
        internal static readonly IReadOnlyList<string> KarazhanPortals = Array.AsReadOnly(new[] { "KAR_073", "KAR_075", "KAR_076", "KAR_077", "KAR_091" });
        internal static readonly IReadOnlyList<string> UldumPlagues = Array.AsReadOnly(new[] { "ULD_707", "ULD_715", "ULD_717", "ULD_718", "ULD_172" });

        /// <summary>The card sets of a "Discover a ... card" form (CARD_SET values of the data): Voyage to the Sunken City 1658, Murder at
        /// Castle Nathria 1691, March of the Lich King 1776, Festival of Legends 1809, TITANS 1858, Showdown in the Badlands 1892,
        /// Whizbang's Workshop 1897, the Year of the Raptor (Into the Emerald Dream 1946, The Lost City of Un'Goro 1952, Across the
        /// Timeways 1957) and the Year of the Scarab (the data's three sets after them: 1980, 1988, 1994).</summary>
        internal static int[] DiscoverSets(string formId) => formId switch
        {
            "SCH_199t30" => new[] { 1658 }, "SCH_199t31" => new[] { 1691 }, "SCH_199t32" => new[] { 1776 }, "SCH_199t33" => new[] { 1809 },
            "SCH_199t34" => new[] { 1858 }, "SCH_199t35" => new[] { 1892 }, "SCH_199t36" => new[] { 1897 },
            "SCH_199t37" => new[] { 1946, 1952, 1957 }, "SCH_199t38" => new[] { 1980, 1988, 1994 }, _ => null
        };

        /// <summary>A generation pool from the whole card list: collectible cards the engine plays, legal in the game's format, with the
        /// retail and owner generation bans (Wave4M17CardsGen.RetailGeneratable), one per identity.</summary>
        internal static Card[] AllPool(IEntity source, Func<Card, bool> where) => Cards.All.Where(c => c.Collectible && c.Implemented
            && Cards.IsFormatLegal(c, source.Game.FormatType) && CardSets.Client.WaveGate.Implemented(c) && !source.Game.BlocksGenerated(c)
            && CardSets.Standard.Wave4M17CardsGen.RetailGeneratable(source, c) && where(c)).GroupBy(c => c.Identity).Select(g => g.First()).ToArray();

        /// <summary>A Dual Class card: two classes in MULTIPLE_CLASSES.</summary>
        internal static bool IsDualClass(Card card)
        {
            int classes = card[GameTag.MULTIPLE_CLASSES], count = 0;
            for (; classes != 0; classes &= classes - 1) count++;
            return count == 2;
        }

        // ------------------------------------------------------------------------------------------------ Treasure Hunter Eudora
        /// <summary>"Cards from other classes": a class card of a class other than the player's (Neutral cards are of no class).</summary>
        internal static bool FromOtherClass(Card card, Controller controller) =>
            card.Class != CardClass.NEUTRAL && card.Class != CardClass.INVALID && card.Class != controller.HeroClass;

        // ------------------------------------------------------------------------------------------------ several Quests at once
        /// <summary>
        /// Begins a Quest ignoring the one-Quest rule (Quest Accepted! TOY_700t14, the owner's notes): a legacy Quest takes the Quest slot or a
        /// place beside it (SecretZone.AddLegacyQuest), a modern quest or Questline its place among the modern quests (QuestRules.Install
        /// with force). A Quest whose card is already active is not begun again; a full secret area begins no modern quest.
        /// </summary>
        internal static bool BeginQuest(Controller controller, IEntity source, string id)
        {
            var card = Cards.FromId(id);
            var zone = controller.SecretZone;
            // A legacy Quest takes a secret slot only beside a Sidequest (OccupiedSecretSlots); QuestRules.Install(force) checks a full
            // secret area for the modern ones.
            if (card == null || ((IEnumerable<Spell>)zone).Any(s => s.Card.IsSameCardAs(card))) return false;
            if (!QuestDefinition.TryGet(card.AssetId, out _) && zone.IsFull && zone.ModernQuests.Any(q => q.Card[(GameTag)1192] != 0)) return false;
            var quest = (Spell)Entity.FromCard(controller, card, new EntityData
            {
                [GameTag.ZONE] = (int)Zone.SECRET, [GameTag.CREATOR] = source.Id, [GameTag.DISPLAYED_CREATOR] = source.Id
            });
            if (QuestDefinition.TryGet(card.AssetId, out _))
            {
                if (QuestRules.Install(quest, force: true)) return true;
                controller.SetasideZone.Add(quest);
                return false;
            }
            quest.Power?.Trigger?.Activate(quest);
            zone.AddLegacyQuest(quest);
            if (controller == controller.Game.CurrentPlayer) quest.IsExhausted = true;
            return true;
        }
    }
}
