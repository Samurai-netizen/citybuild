namespace CityBuilder.Api.Contracts;

/// <summary>The answer of <c>POST /api/v1/account/delete</c> (M1-12 Part B).</summary>
/// <param name="DeletionRequestedAtUtc">When deletion was recorded (UTC).</param>
/// <param name="PurgeAfterUtc">When the privacy grace period ends and permanent purge may run (UTC).</param>
public sealed record DeleteAccountResponse(DateTimeOffset DeletionRequestedAtUtc, DateTimeOffset PurgeAfterUtc);
