#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/claim-goal-reward</c> (<c>core-instructions/05-api-contract.md</c>, M1-04): which goal's reward to
    /// claim. Intent only: the server decides whether it is completed and what it pays.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ClaimGoalRewardRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="goalId">The goal's content id.</param>
        [JsonConstructor]
        public ClaimGoalRewardRequestDto(Guid requestId, string goalId)
        {
            RequestId = requestId;
            GoalId = goalId;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The goal's content id.</summary>
        public string GoalId { get; }
    }
}
