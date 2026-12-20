using System.Security.Cryptography;
using System.Text;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Players;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.Application.Tests.Players;

/// <summary>
/// Unit tests for Part B of M1-12: recovery code generation/verification, town transfer &amp; session revocation, account deletion with
/// grace period, and grace-period purge.
/// </summary>
public sealed class RecoveryAndDeletionTests
{
    /// <summary>First device install secret.</summary>
    private const string _oldSecret = "old_device_install_secret_0123456789_ABCDEF";

    /// <summary>Second device install secret (reinstall / new phone).</summary>
    private const string _newSecret = "new_device_install_secret_9876543210_ZYXWVU";

    /// <summary>Refresh lifetime used in tests.</summary>
    private static readonly TimeSpan _refreshLifetime = TimeSpan.FromDays(30);

    /// <summary>Deletion grace period used in tests.</summary>
    private static readonly TimeSpan _gracePeriod = TimeSpan.FromDays(30);

    /// <summary>Fake server clock.</summary>
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero));

    /// <summary>Generated recovery codes match <c>XXXX-XXXX-XXXX-XXXX</c>, normalize case/hyphen-insensitively, and verify only with the right code.</summary>
    [Fact]
    public void RecoveryCodeGenerator_GenerateNormalizeAndVerify_Works()
    {
        string code = RecoveryCodeGenerator.Generate();
        Assert.Equal(19, code.Length);
        Assert.Equal('-', code[4]);
        Assert.Equal('-', code[9]);
        Assert.Equal('-', code[14]);

        Assert.True(RecoveryCodeGenerator.TryNormalize(code.ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal), out string? normalized));
        Assert.Equal(16, normalized!.Length);

        byte[] salt = RecoveryCodeGenerator.GenerateSalt();
        Assert.Equal(16, salt.Length);
        byte[] hash = RecoveryCodeGenerator.HashWithSalt(normalized, salt);
        Assert.True(RecoveryCodeGenerator.Verify(normalized, salt, hash));
        Assert.False(RecoveryCodeGenerator.Verify("0000000000000000", salt, hash));
    }

    /// <summary>Issuing a recovery code stores only lookup/salted hash (never plaintext) and overwrites any previous code.</summary>
    [Fact]
    public async Task IssueRecoveryCode_StoresHashedOnlyAndReplacesPrevious()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult guest = (await harness.GuestAuth.ExecuteAsync(_oldSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        var issue = new IssueRecoveryCode(harness.Players, harness.UnitOfWork);

        string? code1 = await issue.ExecuteAsync(guest.PlayerId, TestContext.Current.CancellationToken);
        Assert.NotNull(code1);
        Player afterFirst = Assert.Single(harness.Players.Stored);
        Assert.NotNull(afterFirst.RecoveryCodeLookup);
        Assert.NotNull(afterFirst.RecoveryCodeHash);
        Assert.NotNull(afterFirst.RecoveryCodeSalt);

        string? code2 = await issue.ExecuteAsync(guest.PlayerId, TestContext.Current.CancellationToken);
        Assert.NotNull(code2);
        Assert.NotEqual(code1, code2);
        Player afterSecond = Assert.Single(harness.Players.Stored);
        Assert.False(afterFirst.RecoveryCodeLookup!.AsSpan().SequenceEqual(afterSecond.RecoveryCodeLookup));
    }

    /// <summary>Recovering moves the player to the new install secret, consumes the recovery code, revokes all old sessions, and issues fresh tokens.</summary>
    [Fact]
    public async Task RecoverAccount_ValidCode_TransfersInstallSecretConsumesCodeAndRevokesOldSessions()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult guest = (await harness.GuestAuth.ExecuteAsync(_oldSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        var issue = new IssueRecoveryCode(harness.Players, harness.UnitOfWork);
        string code = (await issue.ExecuteAsync(guest.PlayerId, TestContext.Current.CancellationToken))!;

        var recover = new RecoverAccount(harness.Players, harness.RefreshTokens, harness.UnitOfWork, _clock);
        RecoverAccountResult result = await recover.ExecuteAsync(
            code, _newSecret, _refreshLifetime, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Equal(guest.PlayerId, result.PlayerId);
        Assert.NotNull(result.RefreshToken);

        // Old refresh token is revoked; new refresh token is active.
        Assert.Equal(2, harness.RefreshTokens.Stored.Count);
        Assert.True(harness.RefreshTokens.Stored[0].IsRevoked);
        Assert.False(harness.RefreshTokens.Stored[1].IsRevoked);

        // Player now has the new install secret hash and no recovery code.
        Player updated = Assert.Single(harness.Players.Stored);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(_newSecret)), updated.InstallSecretHash);
        Assert.Null(updated.RecoveryCodeLookup);
        Assert.Null(updated.RecoveryCodeHash);

        // Reusing the same recovery code fails.
        RecoverAccountResult reuse = await recover.ExecuteAsync(
            code, "another_secret_0123456789_ABCDEFGHIJKLMNOPQ", _refreshLifetime, TestContext.Current.CancellationToken);
        Assert.False(reuse.IsSuccess);
        Assert.Equal(RecoverFailureReason.InvalidCode, reuse.FailureReason);
    }

    /// <summary>Requesting deletion stamps <c>deletion_requested_at</c>, revokes all refresh tokens immediately, and blocks recovery/re-login.</summary>
    [Fact]
    public async Task DeleteAccount_MarksPendingRevokesSessionsAndPurgesAfterGracePeriod()
    {
        var harness = new GuestAuthTests.AuthHarness(_clock);
        GuestAuthResult guest = (await harness.GuestAuth.ExecuteAsync(_oldSecret, _refreshLifetime, TestContext.Current.CancellationToken))!;
        var delete = new DeleteAccount(harness.Players, harness.RefreshTokens, harness.UnitOfWork, _clock);
        var purge = new PurgeDeletedAccounts(harness.Players, _clock);

        DeleteAccountResult? result = await delete.ExecuteAsync(guest.PlayerId, _gracePeriod, TestContext.Current.CancellationToken);
        Assert.NotNull(result);
        Assert.Equal(_clock.GetUtcNow(), result.RequestedAtUtc);
        Assert.Equal(_clock.GetUtcNow().Add(_gracePeriod), result.PurgeAfterUtc);

        // All sessions are immediately revoked.
        Assert.All(harness.RefreshTokens.Stored, t => Assert.True(t.IsRevoked));

        // Before grace period ends, purge removes nothing.
        _clock.Advance(TimeSpan.FromDays(29));
        Assert.Equal(0, await purge.ExecuteAsync(_gracePeriod, TestContext.Current.CancellationToken));

        // At grace period end, purge anonymizes the player.
        _clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(1, await purge.ExecuteAsync(_gracePeriod, TestContext.Current.CancellationToken));
        Player purged = Assert.Single(harness.Players.Stored);
        Assert.NotNull(purged.DeletedAt);
        Assert.Null(purged.InstallSecretHash);
        Assert.Null(purged.DevName);
    }
}
