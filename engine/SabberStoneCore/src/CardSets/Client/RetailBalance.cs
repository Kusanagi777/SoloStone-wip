using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;

namespace SabberStoneCore.CardSets.Client
{
    /// <summary>One dated number change of a card or token between the engine's 37.0 data (build 254477) and retail.</summary>
    public sealed class RetailBalanceEntry
    {
        public string CardId { get; }
        public string Patch { get; }
        /// <summary>The patch's live date, yyyy-MM-dd.</summary>
        public string Date { get; }
        public GameTag Tag { get; }
        /// <summary>The value in the 37.0 data; null when the card has no such tag.</summary>
        public int? Before { get; }
        /// <summary>The retail value since <see cref="Date"/>; null when retail removed the tag.</summary>
        public int? After { get; }
        internal RetailBalanceEntry(string cardId, string patch, string date, GameTag tag, int? before, int? after)
        { CardId = cardId; Patch = patch; Date = date; Tag = tag; Before = before; After = after; }
    }

    /// <summary>One dated text change of a card between the 37.0 data and retail.</summary>
    public sealed class RetailTextEntry
    {
        public string CardId { get; }
        public string Patch { get; }
        public string Date { get; }
        public string Before { get; }
        public string After { get; }
        internal RetailTextEntry(string cardId, string patch, string date, string before, string after)
        { CardId = cardId; Patch = patch; Date = date; Before = before; After = after; }
    }

    /// <summary>
    /// The retail balance changes since the engine's 37.0 data (facts/violet-hold-2026-09.json, build 254477), up to retail
    /// 37.2.2 (hsdata build 260747): 37.0.2 (2026-11-03), 37.2.2.260263 (2026-12-10) and 37.2.2.260747 (2026-12-15, no change
    /// to a card the engine has). Numbers on cards and tokens (cost, attack, health, durability, quest totals, a printed
    /// script number, a rune cost, a removed Taunt) are one dated <see cref="Entries"/> row each and are applied at card load,
    /// right after RebalancedCore2026 (Loader/CardContainer). Each row checks the 37.0 value first, so a data change under it
    /// fails the load instead of being overwritten. Changes inside effects live in the cards' scripts, each with a comment
    /// naming the patch; docs/parity/retail-delta-37.2.2.md lists every entry of the delta.
    /// The client on the PC stays 37.0: it draws card text from its own data, so it shows the old wording, while the numbers
    /// the engine sends as tags (cost, attack, health, quest totals) show the new values. Card.Text keeps the 37.0 text (the
    /// client-export identity checks pin it); <see cref="ApplyRetailText"/> switches it to the retail text on request.
    /// Later code may choose values by date from <see cref="Entries"/>; Apply always applies all of them.
    /// </summary>
    public static class RetailBalance
    {
        public const string Patch37_0_2 = "37.0.2";
        public const string Patch37_2_2a = "37.2.2.260263";
        public const string Patch37_2_2b = "37.2.2.260747";
        private static readonly Dictionary<string, string> Dates = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [Patch37_0_2] = "2026-11-03", [Patch37_2_2a] = "2026-12-10", [Patch37_2_2b] = "2026-12-15",
        };

        private static RetailBalanceEntry N(string id, string patch, GameTag tag, int? before, int? after) =>
            new RetailBalanceEntry(id, patch, Dates[patch], tag, before, after);
        private static RetailTextEntry T(string id, string patch, string before, string after) =>
            new RetailTextEntry(id, patch, Dates[patch], before, after);

        /// <summary>Every number change, in the delta's card order.</summary>
        public static IReadOnlyList<RetailBalanceEntry> Entries { get; } = Array.AsReadOnly(new[]
        {
            N("BE_009", Patch37_2_2a, GameTag.COST, 9, 10),
            N("BE_012", Patch37_0_2, GameTag.TAG_SCRIPT_DATA_NUM_1, 2, 1),
            N("BE_013t5", Patch37_0_2, GameTag.HEALTH, 3, 2),
            N("BE_036", Patch37_0_2, GameTag.COST, 9, 10),
            N("BE_085t", Patch37_0_2, GameTag.COST, 4, 3),
            N("BE_085t", Patch37_0_2, GameTag.ATK, 3, 2),
            N("BE_085t", Patch37_0_2, GameTag.HEALTH, 5, 4),
            N("BE_222t", Patch37_0_2, GameTag.COST, 5, 3),
            N("BE_222t", Patch37_0_2, GameTag.ATK, 5, 3),
            N("BE_222t", Patch37_0_2, GameTag.HEALTH, 5, 4),
            N("BE_285", Patch37_0_2, GameTag.HEALTH, 3, 4),
            N("BE_285", Patch37_0_2, GameTag.COST_BLOOD, 2, 3),
            N("BE_349t", Patch37_2_2a, GameTag.HEALTH, 2, 1),
            N("BE_552", Patch37_0_2, GameTag.ATK, 2, 3),
            N("BE_553", Patch37_0_2, GameTag.COST, 2, 1),
            N("BE_557", Patch37_0_2, GameTag.COST, 7, 6),
            N("BE_557", Patch37_0_2, GameTag.ATK, 7, 6),
            N("BE_557", Patch37_0_2, GameTag.HEALTH, 7, 6),
            N("BE_722", Patch37_0_2, GameTag.COST, 3, 4),
            N("BE_722", Patch37_0_2, GameTag.ATK, 4, 5),
            N("BE_722", Patch37_0_2, GameTag.HEALTH, 2, 4),
            N("BE_784", Patch37_0_2, GameTag.COST, 10, 9),
            N("CATA_581", Patch37_0_2, GameTag.COST, 6, 5),
            N("DINO_410t", Patch37_0_2, GameTag.TAUNT, 1, null),
            N("JAIL_321", Patch37_0_2, GameTag.HEALTH, 4, 3), // not in the patch notes; dated 37.0.2
            N("JAIL_444", Patch37_0_2, GameTag.COST, 5, 6),
            N("JAIL_444", Patch37_0_2, GameTag.ATK, 5, 6),
            N("SW_039", Patch37_0_2, GameTag.QUEST_PROGRESS_TOTAL, 4, 5),
            N("SW_039t", Patch37_0_2, GameTag.QUEST_PROGRESS_TOTAL, 5, 6),
            N("SW_039t3", Patch37_0_2, GameTag.QUEST_PROGRESS_TOTAL, 5, 6),
            N("TIME_030", Patch37_0_2, GameTag.COST, 5, 7),
            N("TIME_713", Patch37_2_2a, GameTag.COST, 5, 6),
            N("TLC_817t", Patch37_0_2, GameTag.QUEST_PROGRESS_TOTAL, 4, 6),
            N("TLC_817t2", Patch37_0_2, GameTag.QUEST_PROGRESS_TOTAL, 4, 6),        });

        /// <summary>Every text change (typography included): the 37.0 text and the retail 37.2.2 text.</summary>
        public static IReadOnlyList<RetailTextEntry> TextEntries { get; } = Array.AsReadOnly(new[]
        {
            T("BE_008", Patch37_0_2, "After you play a neutral card,& your next spell costs (1) less this turn.",
                "After you play a Neutral card,& your next spell costs (1) less this turn."),
            T("BE_009", Patch37_2_2a, "<b>Old God.</b> <b>Battlecry:</b> End your turn. Yogg-saron takes\nan extra turn for you. <i>(Once per game)</i>",
                "<b>Old God.</b> <b>Battlecry:</b> End your turn. Yogg-Saron takes\nan extra turn for you. <i>(Once per game)</i>"),
            T("BE_012", Patch37_0_2, "[x]<b>Battlecry:</b> If you've cast 2\nShadow spells while holding\nthis, choose a C'Thun ability\nto trigger. <i>({0} left!)</i>@[x]<b>Battlecry:</b> If you've cast 2\nShadow spells while holding\nthis, choose a C'Thun ability\nto trigger. <i>(Ready)</i>@[x]<b>Battlecry:</b> If you've cast 2\nShadow spells while holding\nthis, choose a C'Thun ability\nto trigger.",
                "[x]<b>Battlecry:</b> If you've cast a\nShadow spell while holding\nthis, choose a C'Thun\nability to trigger."),
            T("BE_013", Patch37_0_2, "<b>Old God.</b> If you've triggered all 4 C'Thun abilities this game, this minion's abilities are tripled.",
                "[x]<b>Old God.</b> If you've triggered\nall 4 C'Thun abilities this\ngame, this minion's abilities\nare quadrupled."),
            T("BE_013t1", Patch37_0_2, "Deal 7 damage randomly split among enemies.@Deal 21 damage randomly split among enemies.",
                "Deal 6 damage randomly split among enemies.@Deal 24 damage randomly split among enemies."),
            T("BE_013t2", Patch37_0_2, "[x]Give two other random\nfriendly minions +2/+3.@[x]Give two other random\nfriendly minions +6/+9.",
                "[x]Give two other random\nfriendly minions +2/+2.@[x]Give two other random\nfriendly minions +8/+8."),
            T("BE_013t2e1", Patch37_0_2, "+2/+3",
                "+2/+2"),
            T("BE_013t2e2", Patch37_0_2, "+6/+9",
                "+8/+8"),
            T("BE_013t3", Patch37_0_2, "<b>Lifesteal</b>\nDeal 5 damage to an enemy minion.@<b>Lifesteal</b>\nDeal 15 damage to an enemy minion.",
                "<b>Lifesteal</b>\nDeal 5 damage to an enemy minion.@<b>Lifesteal</b>.\nDeal 20 damage to an enemy minion."),
            T("BE_013t4", Patch37_0_2, "Summon two 2/3 Fanatics with <b>Taunt</b>.@Summon two 6/9 Fanatics with <b>Taunt</b>.",
                "Summon two 2/2 Fanatics with <b>Taunt</b>.@Summon two 8/8 Fanatics with <b>Taunt</b>."),
            T("BE_013t6", Patch37_0_2, "<b>Lifesteal</b>\nDeal 5 damage to an enemy minion.@<b>Lifesteal</b>\nDeal 15 damage to an enemy minion.",
                "<b>Lifesteal</b>\nDeal 5 damage to an enemy minion.@<b>Lifesteal</b>.\nDeal 20 damage to an enemy minion."),
            T("BE_017", Patch37_0_2, "[x]<b>Old God</b>\nCost (1) less for each\n<b>Deathrattle</b> minion you've\n___summoned this game.",
                "[x]<b>Old God</b>\nCosts (1) less for each\n<b>Deathrattle</b> minion you've\n___summoned this game."),
            T("BE_055", Patch37_0_2, "[x]<b>Battlecry:</b> <b>Discover</b> a spell.\nTransform it into a 3/3\nweapon of the same cost that\ncasts it each attack.",
                "[x]<b>Battlecry:</b> <b>Discover</b> a spell.\nTransform it into a 3/3\nweapon of the same Cost that\ncasts it each attack."),
            T("BE_085", Patch37_0_2, "In @ turns, summon\ntwo 3/5 C'thraxxi\nwith <b>Taunt</b>.",
                "In @ turns, summon\ntwo 2/4 C'thraxxi\nwith <b>Taunt</b>."),
            T("BE_143", Patch37_0_2, "<b>Taunt</b>. <b>Battlecry:</b> For each Holy spell in your deck, shuffle in a copy with <b>Cast when Drawn</b>.",
                "<b>Taunt</b>. <b>Battlecry:</b> For each Holy spell in your deck, shuffle in a copy with <b>Casts When Drawn</b>."),
            T("BE_143t2e", Patch37_0_2, "<b>Cast When Drawn</b>.",
                "<b>Casts When Drawn</b>."),
            T("BE_207", Patch37_0_2, "[x]<b><b>Reborn</b>\n</b><b>Deathrattle:</b>& Give all\nminions in your\nhand +1/+1.",
                "[x]<b>Reborn</b>\n<b>Deathrattle:</b>& Give all\nminions in your hand\n+1 Attack."),
            T("BE_207e", Patch37_0_2, "+1/+1",
                "+1 Attack."),
            T("BE_222", Patch37_0_2, "Summon a 5/5 Voidwing with <b>Lifesteal</b>. <i>(The next Shadow spell you play repeats this!)</i>",
                "Summon two 3/4 Voidwings with <b>Lifesteal</b>. <i>(The next Shadow spell you play repeats this!)</i>"),
            T("BE_227", Patch37_0_2, "[x]At the end of your turn, if you\nhave cast a Shadow spell,\nthe enemy takes fatigue.\nOtherwise you do.",
                "[x]At the end of your turn, if you\nhave cast a Shadow spell,\nthe enemy takes Fatigue.\nOtherwise you do."),
            T("BE_349", Patch37_2_2a, "After your hero\nattacks,& summon two\n2/2 Elementals with <b>Rush</b>.",
                "After your hero\nattacks,& summon two\n2/1 Elementals with <b>Rush</b>."),
            T("BE_721", Patch37_0_2, "[x]Costs (2) less for each\n<b>Combo</b> card played this turn.\n<b>Battlecry:</b> Draw a card.",
                "[x]Costs (2) less for each\n<b>Combo</b> card played this turn.\n<b>Battlecry:</b> Draw 2 cards."),
            T("BE_722", Patch37_0_2, "<b>Deathrattle:</b> Get two 1-Cost Larvae with <b><b>Combo</b>s</b> that trigger a Hero Power from another class.",
                "[x]<b>Deathrattle:</b> Get two Larvae\nwith <b><b>Combo</b>s</b> that trigger a\nHero Power from another\nclass. They cost (0)."),
            T("BE_781", Patch37_0_2, "While in your hand, this transforms after you play\na card with a rune.",
                "While in your hand, this transforms after you play\na card with a Rune."),
            T("CAP_405t3", Patch37_0_2, "Steal 2 cards from your opponent's hand.",
                "Steal a card from your opponent's hand."),
            T("CAP_405t5", Patch37_0_2, "Give minions in your hand and battlefield +3/+3.",
                "Give minions in your hand and battlefield +2/+2."),
            T("CAP_405t5e", Patch37_0_2, "+3/+3",
                "+2/+2"),
            T("CAP_405t6", Patch37_0_2, "Summon three random 3-Cost minions.",
                "Summon three random 2-Cost minions."),
            T("CORE_REV_246", Patch37_0_2, "<b>Battlecry:</b> Reduce the Cost of cards copied from your opponent by (3).",
                "<b>Battlecry:</b> Reduce the Cost of cards copied from your opponent by (2)."),
            T("CORE_RLK_121", Patch37_0_2, "After a friendly Undead dies,& draw a card.",
                "After a friendly Undead dies, draw a card."),
            T("CORE_SW_047", Patch37_0_2, "[x]<b>Divine Shield</b>\nAfter a friendly minion loses\n<b>Divine Shield</b>,& give a minion\n__in your hand +5/+5.",
                "[x]<b>Divine Shield</b>\nAfter a friendly minion loses\n<b>Divine Shield</b>, give a minion\n__in your hand +5/+5."),
            T("DINO_402", Patch37_0_2, "Set a friendly minion's stats to 1/1. Fill your board with copies of it.",
                "Set a friendly non-<b>Legendary</b> minion's stats to 1/1. Fill your board with copies of it."),
            T("DINO_410", Patch37_0_2, "[x]<b>Deathrattle:</b> Summon a\nslightly cracked Egg. <i>(Break\n5 times to hatch a 20/20\nBeast with <b>Taunt</b>!)</i>",
                "[x]<b>Deathrattle:</b> Summon\na slightly cracked Egg.\n<i>(Break 5 times to hatch\ninto a 20/20 Beast!)</i>"),
            T("DINO_410t", Patch37_0_2, "<b>Taunt</b>",
                ""),
            T("DINO_410t2", Patch37_0_2, "[x]<b>Deathrattle:</b> Summon a\nmore cracked Egg. <i>(Break\n4 times to hatch a 20/20\nBeast with <b>Taunt</b>!)</i>",
                "[x]<b>Deathrattle:</b> Summon\na more cracked Egg.\n<i>(Break 4 more times to hatch\ninto a 20/20 Beast!)</i>"),
            T("DINO_410t3", Patch37_0_2, "[x]<b>Deathrattle:</b> Summon a\nvery cracked Egg. <i>(Break\n3 times to hatch a 20/20\nBeast with <b>Taunt</b>!)</i>",
                "[x]<b>Deathrattle:</b> Summon\na very cracked Egg.\n<i>(Break 3 more times to hatch\ninto a 20/20 Beast!)</i>"),
            T("DINO_410t4", Patch37_0_2, "[x]<b>Deathrattle:</b> Summon the\nmost cracked Egg. <i>(Break\n2 times to hatch a 20/20\nBeast with <b>Taunt</b>!)</i>",
                "[x]<b>Deathrattle:</b> Summon\nthe most cracked Egg.\n<i>(Break 2 more times to hatch\ninto a 20/20 Beast!)</i>"),
            T("DINO_410t5", Patch37_0_2, "<b>Deathrattle:</b> Summon a\n20/20 Khelos with <b>Taunt</b>.\n<i>(Break to hatch!)</i>",
                "<b>Deathrattle:</b> Summon\na 20/20 Khelos.\n<i>(Break to hatch!)</i>"),
            T("FP1_025", Patch37_0_2, "Destroy a minion,\nthen return it to life with full Health.",
                "[x]Destroy a\nnon-<b>Legendary</b> minion,\nthen return it to life\nwith full Health."),
            T("JAIL_734", Patch37_0_2, "[x]<b>Battlecry:</b> <b>Discover</b> a card\nin your deck. If it's empty,\ngain +4/+4 instead.",
                "[x]<b>Taunt</b>\n<b>Battlecry:</b> <b>Discover</b> a card\nin your deck. If it's empty,\ngain +4/+4 instead."),
            T("LOOT_412", Patch37_0_2, "<b>Deathrattle:</b> Summon a 1/1 copy of a minion from your hand.",
                "<b>Deathrattle:</b> Summon a minion from your hand. Set its stats to 1/1."),
            T("MEND_801", Patch37_0_2, "[x]<b>Divine Shield</b>\nAfter this loses <b>Divine Shield</b>,&\ngive your Silver Hand Recruits\n+1 Health this game.",
                "[x]<b>Divine Shield</b>\nAfter this loses <b>Divine Shield</b>,\ngive your Silver Hand Recruits\n+1 Health this game."),
            T("REV_246", Patch37_0_2, "<b>Battlecry:</b> Reduce the Cost of cards copied from your opponent by (3).",
                "<b>Battlecry:</b> Reduce the Cost of cards copied from your opponent by (2)."),
            T("REV_246e2", Patch37_0_2, "Costs (3) less.",
                "Costs (2) less."),
            T("RLK_121", Patch37_0_2, "After a friendly Undead dies,& draw a card.",
                "After a friendly Undead dies, draw a card."),
            T("SW_039", Patch37_0_2, "<b>Questline:</b> Draw 4 cards in one turn. <b>Reward:</b> Reduce the Cost of the cards drawn by (1).",
                "<b>Questline:</b> Draw 5 cards in one turn. <b>Reward:</b> Reduce the Cost of the cards drawn by (1)."),
            T("SW_039t", Patch37_0_2, "<b>Questline:</b> Draw 5 cards in one turn. <b>Reward:</b> Reduce the Cost of the cards drawn by (1).",
                "<b>Questline:</b> Draw 6 cards in one turn. <b>Reward:</b> Reduce the Cost of the cards drawn by (1)."),
            T("SW_039t3", Patch37_0_2, "<b>Questline:</b> Draw 5 cards in one turn.\n<b>Reward:</b> Demonslayer Kurtrus.",
                "<b>Questline:</b> Draw 6 cards in one turn.\n<b>Reward:</b> Demonslayer Kurtrus."),
            T("SW_047", Patch37_0_2, "[x]<b>Divine Shield</b>\nAfter a friendly minion loses\n<b>Divine Shield</b>,& give a minion\n__in your hand +5/+5.",
                "[x]<b>Divine Shield</b>\nAfter a friendly minion loses\n<b>Divine Shield</b>, give a minion\n__in your hand +5/+5."),
            T("TB_KTRAF_HP_KT_3", Patch37_0_2, "Add a random Naxxramas minion to your hand.",
                "Add a random Naxxramas minion to your hand. It costs (3) less."),
            T("TIME_720", Patch37_0_2, "<b>Taunt</b>\n<b>Battlecry:</b>& Double this minion's Health.",
                "<b>Taunt</b>\n<b>Battlecry:</b> Double this minion's Health."),
            T("TLC_220", Patch37_0_2, "[x]After you summon an\nElemental,& deal 3 damage\nto a random enemy.",
                "[x]After you summon an\nElemental, deal 3 damage\nto a random enemy."),
            T("TLC_817", Patch37_0_2, "[x]<b>Quest:</b> Cast 4 Holy spells\n<b>Reward:</b> Life's Breath.\n<b>Quest:</b> Cast 4 Shadow spells.\n<b>Reward:</b> Death's Touch.",
                "[x]<b>Quest:</b> Cast 6 Holy spells.\n<b>Reward:</b> Life's Breath.\n<b>Quest:</b> Cast 6 Shadow spells.\n<b>Reward:</b> Death's Touch."),
            T("TLC_817t", Patch37_0_2, "[x]<b>Quest:</b> Cast 4 Holy spells.\n<b>Reward:</b> Life's Breath.",
                "[x]<b>Quest:</b> Cast 6 Holy spells.\n<b>Reward:</b> Life's Breath."),
            T("TLC_817t2", Patch37_0_2, "[x]<b>Quest:</b> Cast 4 Shadow spells.\n<b>Reward:</b> Death's Touch.",
                "[x]<b>Quest:</b> Cast 6 Shadow spells.\n<b>Reward:</b> Death's Touch."),
            T("WON_335", Patch37_0_2, "Destroy a minion,\nthen return it to life with full Health.",
                "[x]Destroy a\nnon-<b>Legendary</b> minion,\nthen return it to life\nwith full Health."),        });

        private static readonly Lazy<Dictionary<(string, GameTag), RetailBalanceEntry>> ByCardAndTag =
            new Lazy<Dictionary<(string, GameTag), RetailBalanceEntry>>(() => Entries.ToDictionary(e => (e.CardId, e.Tag)));

        /// <summary>The value the engine plays for a number held as the 37.0 value (<paramref name="catalog"/>), such as an
        /// offline pool member's pinned cost, attack or health: the retail value when a row changes that card and tag from
        /// exactly that value, otherwise <paramref name="catalog"/> unchanged (a value that is already retail stays as it is).</summary>
        public static int Current(string cardId, GameTag tag, int catalog) =>
            cardId != null && ByCardAndTag.Value.TryGetValue((cardId, tag), out var entry) && entry.Before == catalog && entry.After.HasValue
                ? entry.After.Value : catalog;

        internal static void Apply(Dictionary<string, Card> cards)
        {
            foreach (var entry in Entries)
            {
                if (!cards.TryGetValue(entry.CardId, out Card card)) throw new InvalidDataException("RetailBalance: no card " + entry.CardId);
                int? current = card.Tags.TryGetValue(entry.Tag, out int value) ? value : (int?)null;
                if (current != entry.Before)
                    throw new InvalidDataException($"RetailBalance: {entry.CardId} {entry.Tag} is {current?.ToString() ?? "absent"}, expected {entry.Before?.ToString() ?? "absent"}");
                Set(card, entry.Tag, entry.After);
            }
        }

        private static void Set(Card card, GameTag tag, int? value)
        {
            switch (tag)
            {
                case GameTag.COST: card.SetPrintedCost(value.Value); return;
                case GameTag.ATK: card.SetPrintedStats(value.Value, card.Health); return;
                case GameTag.HEALTH:
                case GameTag.DURABILITY:
                    card.SetPrintedHealth(value.Value);
                    if (tag == GameTag.DURABILITY || card.Type == CardType.WEAPON) card.Tags[GameTag.DURABILITY] = value.Value;
                    return;
                case GameTag.TAUNT: card.SetPrintedTaunt(value == 1); return;
                case GameTag.QUEST_PROGRESS_TOTAL:
                    card.Tags[tag] = value.Value;
                    // A quest's Configure registered its definition with the printed total; the definition sets the live tag.
                    if (QuestDefinition.TryGet(card.AssetId, out var d))
                        QuestDefinition.RegisterOrReplace(new QuestDefinition(d.DbfId, value.Value, d.RewardKind, d.RewardCardId,
                            d.Repeatable, d.CountsFullBoardTurns, d.HandCountChanged));
                    return;
                default:
                    if (value.HasValue) card.Tags[tag] = value.Value; else card.Tags.Remove(tag);
                    return;
            }
        }

        /// <summary>Sets Card.Text of every card with a <see cref="TextEntries"/> row dated on or before <paramref name="asOf"/>
        /// (yyyy-MM-dd; null for all) to its retail text. Not called at load: the 37.0 client shows its own text either way.
        /// Returns the number of cards changed.</summary>
        public static int ApplyRetailText(string asOf = null)
        {
            int changed = 0;
            foreach (var entry in TextEntries)
            {
                if (asOf != null && string.CompareOrdinal(entry.Date, asOf) > 0) continue;
                var card = Cards.FromId(entry.CardId);
                if (card == null || card.Text == entry.After) continue;
                card.Text = entry.After;
                changed++;
            }
            return changed;
        }
    }
}
