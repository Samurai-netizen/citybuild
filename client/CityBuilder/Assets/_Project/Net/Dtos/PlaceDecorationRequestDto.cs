#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/place-decoration</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): which owned decoration and the tile it goes on. Intent only.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class PlaceDecorationRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="decorationId">The decoration's content id.</param>
        /// <param name="x">The tile's column.</param>
        /// <param name="y">The tile's row.</param>
        [JsonConstructor]
        public PlaceDecorationRequestDto(Guid requestId, string decorationId, int x, int y)
        {
            RequestId = requestId;
            DecorationId = decorationId;
            X = x;
            Y = y;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The decoration's content id.</summary>
        public string DecorationId { get; }

        /// <summary>The tile's column.</summary>
        public int X { get; }

        /// <summary>The tile's row.</summary>
        public int Y { get; }
    }
}
