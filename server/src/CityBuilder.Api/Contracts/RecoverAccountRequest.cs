using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/auth/recover</c> (M1-12 Part B): the recovery code and the new install's secret. Unknown JSON properties
/// are refused (400).
/// </summary>
/// <param name="RecoveryCode">The single-use recovery code (<c>XXXX-XXXX-XXXX-XXXX</c>).</param>
/// <param name="NewInstallSecret">The new install's client-generated secret (32 to 128 URL-safe ASCII chars).</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RecoverAccountRequest(string? RecoveryCode, string? NewInstallSecret);
