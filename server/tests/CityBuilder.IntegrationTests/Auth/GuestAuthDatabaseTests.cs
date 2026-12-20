using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using CityBuilder.Api.Contracts;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Postgres;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.IntegrationTests.Auth;

/// <summary>
/// PostgreSQL integration tests for <c>POST /api/v1/auth/guest</c> and <c>POST /api/v1/auth/refresh</c> (M1-12 Part A):
/// hashed secret storage, one player per install secret under concurrency, refresh rotation, and stolen-token family revocation.
/// </summary>
/// <param name="server">The shared Testcontainers PostgreSQL server.</param>
[Trait("Category", "Integration")]
public sealed class GuestAuthDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The guest auth path.</summary>
    private static readonly Uri _guestAuth = new("/api/v1/auth/guest", UriKind.Relative);

    /// <summary>The refresh path.</summary>
    private static readonly Uri _refresh = new("/api/v1/auth/refresh", UriKind.Relative);

    /// <summary>A valid 43-char URL-safe install secret.</summary>
    private const string _validSecret = "pg_guest_install_secret_0123456789_ABCDEFGH";

    /// <summary>First guest auth stores the player (with SHA-256 hash only), starter city, starting grant, and hashed refresh token.</summary>
    [Fact]
    public async Task PostGuest_NewSecret_StoresHashedSecretStarterCityAndHashedRefreshToken()
    {
        using HttpClient client = Factory.CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecret }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        GuestAuthResponse? body = await response.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);

        await using CityBuilderDbContext db = Database.CreateContext();
        PlayerRow player = await db.Players.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Null(player.DevName);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(_validSecret)), player.InstallSecretHash);

        RefreshTokenRow tokenRow = await db.RefreshTokens.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(player.Id, tokenRow.PlayerId);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(body.RefreshToken)), tokenRow.TokenHash);
        Assert.Null(tokenRow.RevokedAt);

        Assert.Equal(1, await db.Cities.CountAsync(TestContext.Current.CancellationToken));

        // Returned access token works for GET /api/v1/city.
        using var cityReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/city");
        cityReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", body.AccessToken);
        using HttpResponseMessage cityResponse = await client.SendAsync(cityReq, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, cityResponse.StatusCode);
    }

    /// <summary>Concurrent first guest registrations for the same install secret create exactly one player and one city.</summary>
    [Fact]
    public async Task PostGuest_ConcurrentSameSecret_CreatesOnePlayerAndOneCity()
    {
        using HttpClient client = Factory.CreateClient();
        Task<HttpResponseMessage>[] tasks = Enumerable.Range(0, 5)
            .Select(_ => client.PostAsJsonAsync(_guestAuth, new { installSecret = _validSecret }, TestContext.Current.CancellationToken))
            .ToArray();
        HttpResponseMessage[] responses = await Task.WhenAll(tasks);

        foreach (HttpResponseMessage r in responses)
        {
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            r.Dispose();
        }

        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Equal(1, await db.Players.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await db.Cities.CountAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Refreshing rotates the token in PostgreSQL; reusing the rotated token revokes the entire family in PostgreSQL.</summary>
    [Fact]
    public async Task Security_PostRefresh_ReusingRotatedToken_RevokesEntireFamilyInDatabase()
    {
        using HttpClient client = Factory.CreateClient();
        using HttpResponseMessage guest = await client.PostAsJsonAsync(
            _guestAuth, new { installSecret = _validSecret }, TestContext.Current.CancellationToken);
        GuestAuthResponse initial = (await guest.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;

        using HttpResponseMessage refresh = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = initial.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
        GuestAuthResponse rotated = (await refresh.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;

        // Replay the rotated token: must return 401 and revoke the successor too.
        using HttpResponseMessage reuse = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = initial.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        using HttpResponseMessage afterRevoke = await client.PostAsJsonAsync(
            _refresh, new { refreshToken = rotated.RefreshToken }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, afterRevoke.StatusCode);

        await using CityBuilderDbContext db = Database.CreateContext();
        List<RefreshTokenRow> rows = await db.RefreshTokens.ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.NotNull(row.RevokedAt));
    }
}
