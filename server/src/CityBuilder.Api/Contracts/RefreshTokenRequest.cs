using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/auth/refresh</c> (core-instructions/05-api-contract.md, M1-12): the raw refresh token only. Unknown JSON
/// properties are refused (400).
/// </summary>
/// <param name="RefreshToken">The refresh token previously issued by guest login or refresh.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RefreshTokenRequest(string? RefreshToken);
