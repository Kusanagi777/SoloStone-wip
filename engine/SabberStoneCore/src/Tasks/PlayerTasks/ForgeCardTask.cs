using System;
using SabberStoneCore.Actions;
using SabberStoneCore.Enums;
using SabberStoneCore.Kettle;
using SabberStoneCore.Model.Entities;

namespace SabberStoneCore.Tasks.PlayerTasks
{
    /// <summary>Forge (cards wave 5): pay 2 Mana to turn a card in the hand into its Forged form (ForgeRules). Not a card play.</summary>
    public sealed class ForgeCardTask : PlayerTask
    {
        private ForgeCardTask(Controller controller, IPlayable source)
        {
            PlayerTaskType = PlayerTaskType.FORGE_CARD;
            Game = controller.Game;
            Controller = controller;
            Source = source;
        }

        public static ForgeCardTask Any(Controller controller, IPlayable source) => new ForgeCardTask(controller, source);

        public static bool IsValid(Controller controller, IPlayable source) => controller != null && source != null
            && controller.Game.State == State.RUNNING && controller.Game.Step == Step.MAIN_ACTION
            && controller.Choice == null && controller.Game.CurrentPlayer == controller
            && source.Game == controller.Game && source.Controller == controller && source.Zone == controller.HandZone
            && ForgeRules.HasForge(source.Card)
            && controller.RemainingMana >= ForgeRules.Cost(source);

        public override bool Process()
        {
            if (!IsValid(Controller, Source)) return false;
            int cost = ForgeRules.Cost(Source);
            if (Game.History)
                Game.PowerHistory.Add(PowerHistoryBuilder.BlockStart(BlockType.DECK_ACTION, Source.Id, "", 0, 0));
            int temporary = Math.Min(Controller.TemporaryMana, cost);
            Controller.TemporaryMana -= temporary;
            Controller.UsedMana += cost - temporary;
            Controller.TotalManaSpentThisGame += cost;
            Game.Facts.Paid(Controller, Source, cost, action: SabberStoneCore.Model.HistoryPaymentKind.Forge);
            ForgeRules.Forge(Source);
            Game.DeathProcessingAndAuraUpdate();
            if (Game.History) Game.PowerHistory.Add(PowerHistoryBuilder.BlockEnd());
            return true;
        }

        public override string FullPrint() => $"ForgeCardTask => [{Controller.Name}] forge {Source}";
    }
}
