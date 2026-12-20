#nullable enable

using System;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>Which fix action the stall explainer button triggers (M1-10 part B).</summary>
    public enum StallFixAction
    {
        /// <summary>Assign one free worker to the inspected building.</summary>
        AssignWorker,

        /// <summary>Open the Build menu (to build a Cottage or a missing input producer).</summary>
        OpenBuildMenu,

        /// <summary>Start a hand delivery from or to this building.</summary>
        SendDelivery,

        /// <summary>Resume the paused building.</summary>
        Resume,
    }

    /// <summary>
    /// Explains why a tapped building is stalled and provides one direct fix action (M1-10 part B).
    /// Driven solely by the engine's <see cref="StallReason.Of"/> and <see cref="CityQueries"/>. Immutable; pure C#.
    /// </summary>
    public sealed class StallExplainerModel : IEquatable<StallExplainerModel>
    {
        /// <summary>Creates a stall explainer; use <see cref="Create"/>.</summary>
        private StallExplainerModel(StallKind kind, string explanationText, string actionText, StallFixAction action)
        {
            Kind = kind;
            ExplanationText = explanationText;
            ActionText = actionText;
            Action = action;
        }

        /// <summary>The engine's stall kind.</summary>
        public StallKind Kind { get; }

        /// <summary>Localized sentence explaining why the building is stalled.</summary>
        public string ExplanationText { get; }

        /// <summary>Localized label for the fix button.</summary>
        public string ActionText { get; }

        /// <summary>Which fix the button performs.</summary>
        public StallFixAction Action { get; }

        /// <summary>Creates a stall explainer for <paramref name="building"/>, or null when the building is not stalled.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="city">Current city state.</param>
        /// <param name="building">Inspected building.</param>
        /// <returns>The explainer model, or null if no stall needs fixing.</returns>
        public static StallExplainerModel? Create(GameContent content, CityState city, Building building)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (building.Phase == BuildingPhase.Constructing
                || building.Phase == BuildingPhase.Upgrading
                || building.Phase == BuildingPhase.Queued)
            {
                return null;
            }

            StallReason? reason = StallReason.Of(city, content, building);
            if (reason == null)
            {
                return null;
            }

            switch (reason.Kind)
            {
                case StallKind.NoWorkers:
                {
                    bool hasFreeWorkers = CityQueries.FreeWorkers(city, content) > 0;
                    return hasFreeWorkers
                        ? new StallExplainerModel(
                            StallKind.NoWorkers,
                            Loc.Get("stall.explain.no_workers_free"),
                            Loc.Get("stall.action.assign_worker"),
                            StallFixAction.AssignWorker)
                        : new StallExplainerModel(
                            StallKind.NoWorkers,
                            Loc.Get("stall.explain.no_workers_none"),
                            Loc.Get("stall.action.open_build"),
                            StallFixAction.OpenBuildMenu);
                }

                case StallKind.MissingInput:
                {
                    string itemName = ItemText.ItemName(content, reason.Item);
                    bool hasProducer = HasProducerOf(content, city, reason.Item);
                    return hasProducer
                        ? new StallExplainerModel(
                            StallKind.MissingInput,
                            Loc.Format("stall.explain.missing_input_deliver", itemName),
                            Loc.Get("stall.action.send_delivery"),
                            StallFixAction.SendDelivery)
                        : new StallExplainerModel(
                            StallKind.MissingInput,
                            Loc.Format("stall.explain.missing_input_build", itemName),
                            Loc.Get("stall.action.open_build"),
                            StallFixAction.OpenBuildMenu);
                }

                case StallKind.StorageFull:
                {
                    string itemName = ItemText.ItemName(content, reason.Item);
                    return new StallExplainerModel(
                        StallKind.StorageFull,
                        Loc.Format("stall.explain.storage_full", itemName),
                        Loc.Get("stall.action.send_delivery"),
                        StallFixAction.SendDelivery);
                }

                case StallKind.Paused:
                    return new StallExplainerModel(
                        StallKind.Paused,
                        Loc.Get("stall.explain.paused"),
                        Loc.Get("stall.action.resume"),
                        StallFixAction.Resume);

                default:
                    return null;
            }
        }

        /// <summary>Returns whether the city already has a building whose recipe outputs <paramref name="item"/>.</summary>
        private static bool HasProducerOf(GameContent content, CityState city, ItemId item)
        {
            foreach (Building building in city.Buildings)
            {
                if (!content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition)
                    || definition.Kind != BuildingKind.Producer)
                {
                    continue;
                }

                RecipeDefinition? recipe = definition.GetLevel(building.Level).Recipe;
                if (recipe == null)
                {
                    continue;
                }

                foreach (ItemQuantity output in recipe.Outputs)
                {
                    if (output.Item == item)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool Equals(StallExplainerModel? other)
        {
            return other != null
                && Kind == other.Kind
                && ExplanationText == other.ExplanationText
                && ActionText == other.ActionText
                && Action == other.Action;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => Equals(obj as StallExplainerModel);

        /// <inheritdoc/>
        public override int GetHashCode() => HashCode.Combine(Kind, ExplanationText, ActionText, Action);
    }
}
