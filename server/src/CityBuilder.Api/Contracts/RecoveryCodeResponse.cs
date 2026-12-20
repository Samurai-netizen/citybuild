namespace CityBuilder.Api.Contracts;

/// <summary>The answer of <c>POST /api/v1/account/recovery-code</c> (M1-12 Part B): shown once, stored hashed.</summary>
/// <param name="RecoveryCode">The formatted recovery code (<c>XXXX-XXXX-XXXX-XXXX</c>).</param>
public sealed record RecoveryCodeResponse(string RecoveryCode);
