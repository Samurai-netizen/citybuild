#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>
    /// What the demolish confirmation shows (M1-06): the title, the coins that come back and the goods that would be lost (the engine's
    /// <see cref="Demolition.Preview"/>, the same numbers the server uses), or the sentence of the refusal the server would give instead. A
    /// courtesy, not the rule: the server checks the command again. Immutable; make one when the player taps Demolish.
    /// </summary>
    public sealed class DemolishConfirmation
    {
        /// <summary>Creates the confirmation from its texts and intent.</summary>
        private DemolishConfirmation(string titleText, string refundText, string lossText, string refusalText, CommandIntent? intent)
        {
            TitleText = titleText;
            RefundText = refundText;
            LossText = lossText;
            RefusalText = refusalText;
            Intent = intent;
        }

        /// <summary>The question at the top, for example <c>Demolish Cottage?</c>.</summary>
        public string TitleText { get; }

        /// <summary>The coins that come back, for example <c>You get 25 Coins back</c>; empty when refused.</summary>
        public string RefundText { get; }

        /// <summary>The goods that would be lost, for example <c>Lost with it: 20 Logs, 5 Planks</c>; empty when nothing would be.</summary>
        public string LossText { get; }

        /// <summary>Why the building can't be demolished now (the server's sentence for that code); empty when it can.</summary>
        public string RefusalText { get; }

        /// <summary>Whether the Demolish button is offered.</summary>
        public bool CanDemolish => Intent != null;

        /// <summary>The command to send on Demolish, accepting the loss only when goods would be lost; null when refused.</summary>
        public CommandIntent? Intent { get; }

        /// <summary>
        /// The confirmation for demolishing building <paramref name="buildingId"/> of <paramref name="city"/>, refused in the server's order of
        /// checks: busy (not finished, upgrading or with an upgrade waiting or queued), not demolishable (the Town Hall), a house whose workers
        /// are at work, the science building while a research runs.
        /// </summary>
        /// <param name="content">The game content.</param>
        /// <param name="city">The displayed city.</param>
        /// <param name="buildingId">The building's id.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> or <paramref name="city"/> is null.</exception>
        public static DemolishConfirmation Create(GameContent content, CityState city, int buildingId)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (!city.TryGetBuilding(buildingId, out Building? building) || !content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition))
            {
                return Refused(Loc.Get("demolish.title_fallback"), ApiErrorCodes.BuildingNotFound);
            }

            string title = Loc.Format("demolish.title", Loc.BuildingName(content, building.TypeId));
            string? refusal = RefusalCode(content, city, building, definition);
            if (refusal != null)
            {
                return Refused(title, refusal);
            }

            DemolitionPreview preview = Demolition.Preview(city, content, building);
            string refund = Loc.Format("demolish.refund", preview.Refund.ToString(CultureInfo.InvariantCulture), ItemText.ItemName(content, content.Currency));
            string loss = preview.Lost.Count == 0 ? string.Empty : Loc.Format("demolish.loss", ItemText.Quantities(content, preview.Lost, ", "));
            return new DemolishConfirmation(title, refund, loss, string.Empty, CommandIntent.DemolishBuilding(buildingId, preview.Lost.Count > 0));
        }

        /// <summary>The code the server would refuse the demolition with, or null when it would take it (<c>CityRules.DemolishBuilding</c>).</summary>
        private static string? RefusalCode(GameContent content, CityState city, Building building, BuildingDefinition definition)
        {
            if (building.Phase == BuildingPhase.Upgrading || building.HasUpgradeWaiting || building.HasUpgradeQueued)
            {
                return ApiErrorCodes.BuildingBusy;
            }

            if (!definition.Demolishable)
            {
                return ApiErrorCodes.NotDemolishable;
            }

            if (building.IsBuilt && definition.GetLevel(building.Level).WorkersProvided > CityQueries.FreeWorkers(city, content))
            {
                return ApiErrorCodes.InsufficientWorkers;
            }

            if (building.IsBuilt && definition.Kind == BuildingKind.Science && city.ActiveResearch != null)
            {
                return ApiErrorCodes.ResearchInProgress;
            }

            return null;
        }

        /// <summary>A refused confirmation with the player's sentence for <paramref name="code"/>.</summary>
        private static DemolishConfirmation Refused(string title, string code)
        {
            string sentence = FeedbackMessages.TryGetErrorMessage(code, out string message) ? message : code;
            return new DemolishConfirmation(title, string.Empty, string.Empty, sentence, null);
        }
    }
}
