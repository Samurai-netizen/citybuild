#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/put-away-decoration</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): the tile whose decoration goes back to the owned ones.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class PutAwayDecorationRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="x">The tile's column.</param>
        /// <param name="y">The tile's row.</param>
        [JsonConstructor]
        public PutAwayDecorationRequestDto(Guid requestId, int x, int y)
        {
            RequestId = requestId;
            X = x;
            Y = y;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The tile's column.</summary>
        public int X { get; }

        /// <summary>The tile's row.</summary>
        public int Y { get; }
    }
}
