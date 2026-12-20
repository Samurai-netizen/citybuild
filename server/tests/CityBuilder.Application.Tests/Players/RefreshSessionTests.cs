using System.Security.Cryptography;
using System.Text;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Players;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.Application.Tests.Players;

/// <summary>
/// Unit tests for <see cref="RefreshSession"/> (M1-12 Part A): valid rotation within a token family, expiry against the server clock,
/// unknown token refusal, and stolen-token reuse revoking the entire family (<c>07-security-model.md</c>).
/// </summary>
public sealed class RefreshSessionTests
{
    /// <summary>A valid 43-character URL-safe install secret used to seed a session.</summary>
    private const string _validSecret = "abcdefghijklmnopqrstuvwxyz0123456789ABCDEFG";

    /// <summary>The sliding refresh lifetime used by tests.</summary>
    private static readonly TimeSpan _refreshLifetime = TimeSpan.FromDays(30);

    /// <summary>The test server clock.</summary>
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Refreshing an active token revokes it, links it to its successor in the same family, and returns the new token.</summary>
    [Fact]
    public async Task ExecuteAsync_ValidToken_RotatesWithinSameFamily()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult initial = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        _clock.Advance(TimeSpan.FromDays(5));

        RefreshSessionResult rotated = await harness.RefreshSession.ExecuteAsync(
            initial.RefreshToken, _refreshLifetime, TestContext.Current.CancellationToken);

        Assert.True(rotated.IsSuccess);
        Assert.Equal(initial.PlayerId, rotated.PlayerId);
        Assert.NotNull(rotated.RefreshToken);
        Assert.NotEqual(initial.RefreshToken, rotated.RefreshToken);
        Assert.Equal(_clock.GetUtcNow().Add(_refreshLifetime), rotated.RefreshExpiresAt);

        Assert.Equal(2, harness.RefreshTokens.Stored.Count);
        RefreshToken firstRow = harness.RefreshTokens.Stored[0];
        RefreshToken secondRow = harness.RefreshTokens.Stored[1];
        Assert.Equal(firstRow.FamilyId, secondRow.FamilyId);
        Assert.True(firstRow.IsRevoked);
        Assert.Equal(secondRow.Id, firstRow.ReplacedById);
        Assert.False(secondRow.IsRevoked);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(rotated.RefreshToken!)), secondRow.TokenHash);
    }

    /// <summary>Reusing an already rotated refresh token (stolen-token detection) fails with <see cref="RefreshFailureReason.Reused"/> and revokes the active successor too.</summary>
    [Fact]
    public async Task Security_ExecuteAsync_ReusedRotatedToken_RevokesEntireFamily()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult initial = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        RefreshSessionResult rotated = await harness.RefreshSession.ExecuteAsync(
            initial.RefreshToken, _refreshLifetime, TestContext.Current.CancellationToken);
        Assert.True(rotated.IsSuccess);

        // Replay the first (already rotated) refresh token: attacker or victim re-presenting a stolen token.
        RefreshSessionResult replay = await harness.RefreshSession.ExecuteAsync(
            initial.RefreshToken, _refreshLifetime, TestContext.Current.CancellationToken);

        Assert.False(replay.IsSuccess);
        Assert.Equal(RefreshFailureReason.Reused, replay.FailureReason);
        Assert.Equal(initial.PlayerId, replay.PlayerId);
        Assert.All(harness.RefreshTokens.Stored, token => Assert.True(token.IsRevoked));

        // The successor token from the same family is now dead as well.
        RefreshSessionResult afterRevoke = await harness.RefreshSession.ExecuteAsync(
            rotated.RefreshToken!, _refreshLifetime, TestContext.Current.CancellationToken);
        Assert.False(afterRevoke.IsSuccess);
        Assert.Equal(RefreshFailureReason.Reused, afterRevoke.FailureReason);
    }

    /// <summary>A refresh token at or past its expiry against the server clock is refused with <see cref="RefreshFailureReason.Expired"/>.</summary>
    [Fact]
    public async Task ExecuteAsync_ExpiredToken_FailsWithExpired()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult initial = (await harness.GuestAuth.ExecuteAsync(_validSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        _clock.Advance(_refreshLifetime);

        RefreshSessionResult result = await harness.RefreshSession.ExecuteAsync(
            initial.RefreshToken, _refreshLifetime, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(RefreshFailureReason.Expired, result.FailureReason);
    }

    /// <summary>An unknown refresh token is refused with <see cref="RefreshFailureReason.NotFound"/>.</summary>
    [Fact]
    public async Task ExecuteAsync_UnknownToken_FailsWithNotFound()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);

        RefreshSessionResult result = await harness.RefreshSession.ExecuteAsync(
            "unknown_token_that_is_at_least_32_characters_long_1234", _refreshLifetime, TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal(RefreshFailureReason.NotFound, result.FailureReason);
    }
}
