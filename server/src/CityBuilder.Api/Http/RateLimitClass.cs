namespace CityBuilder.Api.Http;

/// <summary>Which limit an endpoint counts against (<see cref="RateLimitOptions"/>).</summary>
public enum RateLimitClass
{
    /// <summary>The command endpoints: per player, the burst and the sustained limit.</summary>
    Commands,

    /// <summary><c>GET /city</c>: per player.</summary>
    City,

    /// <summary>The dev login: per remote address.</summary>
    DevLogin,

    /// <summary><c>GET /content</c>: per player, a budget of its own.</summary>
    Content,

    /// <summary><c>POST /auth/guest</c>: per remote address (plus a per-device limit in <see cref="DeviceRateLimiter"/>).</summary>
    GuestAuth,

    /// <summary><c>POST /auth/refresh</c>: per remote address (plus a per-device limit in <see cref="DeviceRateLimiter"/>).</summary>
    Refresh,

    /// <summary><c>POST /auth/recover</c>: per remote address (stops recovery-code brute force).</summary>
    Recover,

    /// <summary>Authenticated account endpoints (<c>/account/recovery-code</c>, <c>/account/delete</c>): per player.</summary>
    Account,

    /// <summary>Client diagnostic error reports (<c>POST /api/v1/client-errors</c>): per player (M1-13).</summary>
    ClientErrors,
}

/// <summary>
/// The endpoint metadata that puts an endpoint in a <see cref="RateLimitClass"/>. The limiter reads it from the matched endpoint, so a
/// route group marks all its endpoints at once, and a test can check that no endpoint was left out.
/// </summary>
/// <param name="Class">The limit the endpoint counts against.</param>
public sealed record RateLimitMetadata(RateLimitClass Class);
