using System.Threading.RateLimiting;
using CityBuilder.Application.Players;
using Microsoft.Extensions.Options;

namespace CityBuilder.Api.Http;

/// <summary>
/// Per-device/per-credential fixed-window rate limiter for <c>POST /api/v1/auth/guest</c> and <c>POST /api/v1/auth/refresh</c>
/// (M1-12, <c>core-instructions/07-security-model.md</c>). Partitions by the hex SHA-256 hash of the presented credential so raw secrets
/// are never kept as keys or logged. Singleton.
/// </summary>
public sealed class DeviceRateLimiter : IDisposable
{
    /// <summary>Fixed-window limiter for guest auth keyed by install secret hash.</summary>
    private readonly PartitionedRateLimiter<string> _guest;

    /// <summary>Fixed-window limiter for refresh keyed by refresh token hash.</summary>
    private readonly PartitionedRateLimiter<string> _refresh;

    /// <summary>Creates the limiters from the validated <see cref="RateLimitOptions"/>.</summary>
    /// <param name="options">The rate-limit settings.</param>
    public DeviceRateLimiter(IOptions<RateLimitOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        RateLimitOptions limits = options.Value;
        _guest = CreateFixedWindow(limits.GuestAuthPerDevice);
        _refresh = CreateFixedWindow(limits.RefreshPerDevice);
    }

    /// <summary>Attempts to acquire a permit for a guest auth request from this install secret.</summary>
    /// <param name="installSecret">The validated raw install secret (hashed immediately; never stored or logged).</param>
    /// <param name="retryAfterSeconds">Whole seconds until the window resets when denied.</param>
    /// <returns><see langword="true"/> when allowed; <see langword="false"/> when rate-limited.</returns>
    public bool TryAcquireGuest(string installSecret, out int retryAfterSeconds) =>
        TryAcquire(_guest, HashKey(installSecret), out retryAfterSeconds);

    /// <summary>Attempts to acquire a permit for a refresh request from this refresh token.</summary>
    /// <param name="refreshToken">The validated raw refresh token (hashed immediately; never stored or logged).</param>
    /// <param name="retryAfterSeconds">Whole seconds until the window resets when denied.</param>
    /// <returns><see langword="true"/> when allowed; <see langword="false"/> when rate-limited.</returns>
    public bool TryAcquireRefresh(string refreshToken, out int retryAfterSeconds) =>
        TryAcquire(_refresh, HashKey(refreshToken), out retryAfterSeconds);

    /// <inheritdoc />
    public void Dispose()
    {
        _guest.Dispose();
        _refresh.Dispose();
    }

    /// <summary>Builds a partitioned fixed-window limiter for one <see cref="RateRule"/>.</summary>
    /// <param name="rule">The configured limit and window.</param>
    /// <returns>The limiter.</returns>
    private static PartitionedRateLimiter<string> CreateFixedWindow(RateRule rule) =>
        PartitionedRateLimiter.Create<string, string>(key => RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rule.Limit,
                Window = TimeSpan.FromSeconds(rule.WindowSeconds),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));

    /// <summary>Hashes a raw credential to a hex partition key.</summary>
    /// <param name="secret">The raw credential.</param>
    /// <returns>The uppercase hex SHA-256 digest.</returns>
    private static string HashKey(string secret) => Convert.ToHexString(SecretHasher.HashUtf8(secret));

    /// <summary>Acquires one permit from <paramref name="limiter"/> for <paramref name="key"/>.</summary>
    /// <param name="limiter">The partitioned limiter.</param>
    /// <param name="key">The hashed partition key.</param>
    /// <param name="retryAfterSeconds">Retry-After in whole seconds when denied.</param>
    /// <returns><see langword="true"/> when allowed.</returns>
    private static bool TryAcquire(PartitionedRateLimiter<string> limiter, string key, out int retryAfterSeconds)
    {
        using RateLimitLease lease = limiter.AttemptAcquire(key);
        if (lease.IsAcquired)
        {
            retryAfterSeconds = 0;
            return true;
        }

        retryAfterSeconds = lease.TryGetMetadata(MetadataName.RetryAfter, out TimeSpan retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 1;
        return false;
    }
}
