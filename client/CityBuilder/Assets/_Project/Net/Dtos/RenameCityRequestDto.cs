#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/rename-city</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): the town's new name, as typed (nothing trimmed). Intent only: no cost.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RenameCityRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="name">The new name, as typed.</param>
        [JsonConstructor]
        public RenameCityRequestDto(Guid requestId, string name)
        {
            RequestId = requestId;
            Name = name;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The new name, as typed.</summary>
        public string Name { get; }
    }
}
