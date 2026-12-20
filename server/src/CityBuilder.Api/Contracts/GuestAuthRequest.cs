using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/auth/guest</c> (core-instructions/05-api-contract.md, M1-12): the client-generated install secret only.
/// Unknown JSON properties are refused (400).
/// </summary>
/// <param name="InstallSecret">The client-generated install secret (32 to 128 URL-safe ASCII characters).</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record GuestAuthRequest(string? InstallSecret);
