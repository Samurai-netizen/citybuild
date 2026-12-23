using System;

namespace CityBuilder.Client.Net
{
    /// <summary>A confirmed restart request for the authenticated city.</summary>
    public sealed class RestartCityRequestDto
    {
        /// <summary>Creates a confirmation with the request id used for retries.</summary>
        public RestartCityRequestDto(Guid requestId) => RequestId = requestId;

        /// <summary>The request id shared by retries.</summary>
        public Guid RequestId { get; }

        /// <summary>The user accepted the explicit restart confirmation.</summary>
        public bool Confirm => true;
    }
}
