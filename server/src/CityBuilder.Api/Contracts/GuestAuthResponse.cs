namespace CityBuilder.Api.Contracts;

/// <summary>The answer of <c>POST /api/v1/auth/guest</c> and <c>POST /api/v1/auth/refresh</c> (core-instructions/05-api-contract.md, M1-12).</summary>
/// <param name="AccessToken">The signed bearer JWT for <c>Authorization: Bearer …</c>.</param>
/// <param name="ExpiresAtUtc">When the access token expires (UTC).</param>
/// <param name="RefreshToken">The opaque refresh token to present at <c>POST /api/v1/auth/refresh</c>.</param>
/// <param name="RefreshExpiresAtUtc">When the refresh token expires (UTC).</param>
public sealed record GuestAuthResponse(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshExpiresAtUtc);
