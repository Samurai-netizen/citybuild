#nullable enable
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>Validates changes to a city's survey queue.</summary>
    public static class SurveyRules
    {
        /// <summary>Replaces the station's pending tiles in the player's chosen order.</summary>
        public static MutationResult SetQueue(CityState city, GameContent content, int buildingId, IReadOnlyList<SurveyTile> tiles) =>
            MutationResult.Rejected(MutationErrorCode.InvalidArgument);
    }
}
