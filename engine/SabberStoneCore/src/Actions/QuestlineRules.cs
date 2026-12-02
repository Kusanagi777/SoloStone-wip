using System;
using System.Collections.Generic;
using System.Linq;
using SabberStoneCore.Enums;
using SabberStoneCore.Model;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Actions
{
    /// <summary>
    /// Sidequests (Descent of Dragons) and Questlines (United in Stormwind), cards wave 5 (H7). Both are modern quests (QuestDefinition,
    /// QuestRules.Advance, the quest zone): a Sidequest sits beside one Quest and counts as a Secret slot (up to five, one copy of each);
    /// it completes once, runs its reward effect and is gone. A Questline is one Quest slot of three stages, each its own card row
    /// with its own condition and total: completing a stage runs the reward its text names and puts the next stage into play at once
    /// (progress beyond the total is not carried over); the last stage gives its reward card to the hand (a full hand holds it back).
    /// Each stage declares its reward and next stage through <see cref="Declare"/>; the condition is the stage's trigger, which calls
    /// <see cref="QuestRules.Advance"/>. Private tags 31500-31509 are a stage's memory (cards counted, the turn of the last count).
    /// </summary>
    public static class QuestlineRules
    {
        public const GameTag Memory1 = (GameTag)31500, Memory2 = (GameTag)31501, Memory3 = (GameTag)31502, Memory4 = (GameTag)31503,
            Memory5 = (GameTag)31504, Memory6 = (GameTag)31505, Memory7 = (GameTag)31506, Memory8 = (GameTag)31507;
        public static bool IsInternalTag(GameTag tag) => (int)tag >= 31500 && (int)tag <= 31509;

        private sealed class Stage { public Action<Spell> Reward; public string Next; public string FinalCard; }

        private static readonly Dictionary<int, Stage> Stages = new Dictionary<int, Stage>();
        private static readonly HashSet<int> AttackGainStages = new HashSet<int>();

        /// <summary>The Configure of a quest stage: its reward effect, the next stage's card id and the final reward card (last stage).</summary>
        public static Action<Card> Declare(Action<Spell> reward, string next = null, string finalCard = null, bool heroAttackGain = false) => card =>
        {
            card.ExcludeFromLegacyRandomPools = true;
            QuestDefinition.RegisterOrReplace(new QuestDefinition(card.AssetId, card[GameTag.QUEST_PROGRESS_TOTAL], QuestRewardKind.Custom, card.Id));
            Stages[card.AssetId] = new Stage { Reward = reward, Next = next, FinalCard = finalCard };
            if (heroAttackGain) AttackGainStages.Add(card.AssetId); else AttackGainStages.Remove(card.AssetId);
        };

        internal static void Reward(Spell spell)
        {
            if (!Stages.TryGetValue(spell.Card.AssetId, out var stage)) return;
            stage.Reward?.Invoke(spell);
            if (stage.FinalCard != null) QuestRules.GrantCardReward(spell.Controller, stage.FinalCard, spell.Id);
        }

        /// <summary>A completed Questline stage was moved out of play: the next stage goes into play.</summary>
        internal static void Completed(Spell spell)
        {
            if (!Stages.TryGetValue(spell.Card.AssetId, out var stage) || stage.Next == null) return;
            var controller = spell.Controller;
            var next = (Spell)Entity.FromCard(controller, Cards.FromId(stage.Next), new EntityData {
                [GameTag.ZONE] = (int)Zone.SECRET, [GameTag.DISPLAYED_CREATOR] = spell.Id });
            // Cards wave 10: a Questline begun beside a legacy Quest (Quest Accepted!) goes on beside it.
            QuestRules.Install(next, force: controller.SecretZone.HasLegacyQuest);
        }

        /// <summary>The hero gained Attack (an enchantment): stages that count it advance by the amount.</summary>
        internal static void HeroAttackGained(Hero hero, int amount)
        {
            var zone = hero.Controller?.SecretZone;
            if (zone == null || zone.ModernQuests.Count == 0 || AttackGainStages.Count == 0) return;
            foreach (var quest in zone.ModernQuests.ToArray())
                if (AttackGainStages.Contains(quest.Card.AssetId)) QuestRules.Advance(quest, amount);
        }

        /// <summary>SW_091t5 (Blightborn Tamsin): the enemy hero a hit on <paramref name="hero"/> goes to instead (its owner's turn); else null.</summary>
        internal static Hero BlightbornRedirect(Hero hero)
        {
            var c = hero.Controller;
            var game = c?.Game;
            if (game == null || game.CurrentPlayer != c || hero != c.Hero || game.State == State.COMPLETE) return null;
            if (QuestRules.PlayerEffectStacks(c, "SW_091t5") == 0) return null;
            var enemy = c.Opponent.Hero;
            return enemy != null && enemy != hero ? enemy : null;
        }

        /// <summary>The turn counter of a stage's memory: true the first time per turn.</summary>
        public static bool FirstThisTurn(Spell quest, GameTag memory)
        {
            if (quest[memory] == quest.Game.Turn) return false;
            quest[memory] = quest.Game.Turn;
            return true;
        }
    }
}
