#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/cancel-research</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): the research the player means to cancel; one that already finished is never cancelled. Intent only: no refund.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class CancelResearchRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="researchId">The research's content id.</param>
        [JsonConstructor]
        public CancelResearchRequestDto(Guid requestId, string researchId)
        {
            RequestId = requestId;
            ResearchId = researchId;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The research's content id.</summary>
        public string ResearchId { get; }
    }
}
