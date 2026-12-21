using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>
/// Client error report endpoint verification (M1-13 part C): <c>POST /api/v1/client-errors</c> requires authentication, stores a bounded
/// report without any personal data, refuses oversized or PII-bearing payloads, and enforces its per-player rate limit.
/// </summary>
/// <param name="server">The run's PostgreSQL 18.6 container.</param>
[Trait("Category", "Integration")]
public sealed class ClientErrorReportDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>An anonymous caller without a Bearer token is refused with <c>401 Unauthorized</c>.</summary>
    [Fact]
    public async Task PostClientError_WithoutToken_Returns401()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using HttpClient client = Factory.CreateClient();

        using HttpResponseMessage response = await client.PostAsync(
            new Uri("/api/v1/client-errors", UriKind.Relative),
            JsonBody(new
            {
                clientVersion = "0.1.0",
                platform = "Android",
                errorType = "NullReferenceException",
                message = "Missing reference in TownHud",
                stackTrace = "at TownHud.Refresh()",
                context = "town_view",
            }),
            cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// An authenticated player posting a valid bounded report receives <c>202 Accepted</c>, and the stored row in
    /// <c>client_error_reports</c> keeps only the error fields with no personal data columns (no player id, IP, or device secret).
    /// </summary>
    [Fact]
    public async Task PostClientError_ValidReport_Returns202AndStoresWithoutPersonalData()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using HttpClient client = Factory.CreateClient();
        string token = await RegisterGuestAsync(client, "aaaa1111aaaa1111aaaa1111aaaa1111aaaa1111aaaa1111", cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedPost(token, new
        {
            clientVersion = "0.1.0-alpha1",
            platform = "Android 13",
            errorType = "InvalidOperationException",
            message = "Snapshot state version mismatch during redraw",
            stackTrace = "at CityView.ApplySnapshot() in CityView.cs:line 84",
            context = "city_poll",
        });

        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        await using CityBuilderDbContext db = Database.CreateContext();
        List<string> columns = await db.Database
            .SqlQueryRaw<string>(
                "SELECT column_name::text AS \"Value\" FROM information_schema.columns " +
                "WHERE table_schema = 'public' AND table_name = 'client_error_reports' ORDER BY column_name")
            .ToListAsync(cancellationToken);

        Assert.Equal(
            ["client_version", "context", "error_type", "id", "message", "platform", "received_at", "stack_trace"],
            columns);

        int rowCount = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM client_error_reports")
            .SingleAsync(cancellationToken);
        Assert.Equal(1, rowCount);
    }

    /// <summary>
    /// Reports with missing required fields, values beyond the field length bounds, or embedded personal/secret markers (Bearer tokens,
    /// JWTs, or email addresses) are refused with <c>400 Bad Request</c> and nothing is written to the database.
    /// </summary>
    /// <param name="errorType">The error type field.</param>
    /// <param name="message">The error message field.</param>
    /// <param name="stackTrace">Optional stack trace field.</param>
    [Theory]
    [InlineData("", "Something broke", null)]
    [InlineData("NullReferenceException", "", null)]
    [InlineData("NullReferenceException", "Authorization: Bearer secret-token-value", null)]
    [InlineData("NullReferenceException", "User player@example.com crashed", null)]
    [InlineData("NullReferenceException", "Token eyJhbGciOiJIUzI1NiJ9.payload.sig leaked", null)]
    public async Task PostClientError_InvalidOrPiiPayload_Returns400AndStoresNothing(
        string errorType, string message, string? stackTrace)
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using HttpClient client = Factory.CreateClient();
        string token = await RegisterGuestAsync(client, "bbbb2222bbbb2222bbbb2222bbbb2222bbbb2222bbbb2222", cancellationToken);

        using HttpRequestMessage request = CreateAuthorizedPost(token, new
        {
            clientVersion = "0.1.0",
            platform = "Android",
            errorType,
            message,
            stackTrace,
            context = "boot",
        });

        using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await using CityBuilderDbContext db = Database.CreateContext();
        int rowCount = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*)::int AS \"Value\" FROM client_error_reports")
            .SingleAsync(cancellationToken);
        Assert.Equal(0, rowCount);
    }

    /// <summary>Reports whose message or stack trace exceed the configured character bounds are refused with <c>400 Bad Request</c>.</summary>
    [Fact]
    public async Task PostClientError_OversizedFields_Returns400()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        using HttpClient client = Factory.CreateClient();
        string token = await RegisterGuestAsync(client, "cccc3333cccc3333cccc3333cccc3333cccc3333cccc3333", cancellationToken);

        using HttpRequestMessage oversizedMessage = CreateAuthorizedPost(token, new
        {
            clientVersion = "0.1.0",
            platform = "Android",
            errorType = "Exception",
            message = new string('x', 513),
            stackTrace = (string?)null,
            context = (string?)null,
        });

        using HttpResponseMessage response1 = await client.SendAsync(oversizedMessage, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response1.StatusCode);

        using HttpRequestMessage oversizedStack = CreateAuthorizedPost(token, new
        {
            clientVersion = "0.1.0",
            platform = "Android",
            errorType = "Exception",
            message = "Boom",
            stackTrace = new string('s', 2049),
            context = (string?)null,
        });

        using HttpResponseMessage response2 = await client.SendAsync(oversizedStack, cancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, response2.StatusCode);
    }

    /// <summary>
    /// Exceeding <c>RateLimits:ClientErrors</c> returns <c>429 Too Many Requests</c> with <c>Retry-After</c> for that player while
    /// another authenticated player retains their own quota.
    /// </summary>
    [Fact]
    public async Task PostClientError_OverRateLimit_Returns429PerPlayer()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using WebApplicationFactory<Program> limited = Factory.WithWebHostBuilder(host => host
            .UseSetting("RateLimits:ClientErrors:Limit", "2")
            .UseSetting("RateLimits:ClientErrors:WindowSeconds", "60"));
        using HttpClient client = limited.CreateClient();

        string tokenA = await RegisterGuestAsync(client, "dddd4444dddd4444dddd4444dddd4444dddd4444dddd4444", cancellationToken);
        string tokenB = await RegisterGuestAsync(client, "eeee5555eeee5555eeee5555eeee5555eeee5555eeee5555", cancellationToken);

        object payload = new
        {
            clientVersion = "0.1.0",
            platform = "Android",
            errorType = "TimeoutException",
            message = "Poll timed out",
            stackTrace = (string?)null,
            context = "poll",
        };

        using HttpResponseMessage first = await client.SendAsync(CreateAuthorizedPost(tokenA, payload), cancellationToken);
        using HttpResponseMessage second = await client.SendAsync(CreateAuthorizedPost(tokenA, payload), cancellationToken);
        using HttpResponseMessage third = await client.SendAsync(CreateAuthorizedPost(tokenA, payload), cancellationToken);
        using HttpResponseMessage otherPlayer = await client.SendAsync(CreateAuthorizedPost(tokenB, payload), cancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.True(third.Headers.Contains("Retry-After"));
        Assert.Equal(HttpStatusCode.Accepted, otherPlayer.StatusCode);
    }

    /// <summary>Registers a guest player and returns their Bearer access token.</summary>
    /// <param name="client">The test HTTP client.</param>
    /// <param name="installSecret">The unique install secret for this test guest.</param>
    /// <param name="cancellationToken">Cancels the HTTP request.</param>
    /// <returns>The JWT access token.</returns>
    private static async Task<string> RegisterGuestAsync(
        HttpClient client, string installSecret, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await client.PostAsync(
            new Uri("/api/v1/auth/guest", UriKind.Relative),
            JsonBody(new { installSecret }),
            cancellationToken);
        response.EnsureSuccessStatusCode();
        using JsonDocument doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return doc.RootElement.GetProperty("accessToken").GetString()!;
    }

    /// <summary>Creates an authorized POST request to <c>/api/v1/client-errors</c>.</summary>
    /// <param name="token">The Bearer access token.</param>
    /// <param name="payload">The JSON request body object.</param>
    /// <returns>The constructed HTTP request.</returns>
    private static HttpRequestMessage CreateAuthorizedPost(string token, object payload)
    {
        HttpRequestMessage request = new(HttpMethod.Post, "/api/v1/client-errors")
        {
            Content = JsonBody(payload),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }

    /// <summary>Serializes an anonymous payload object as UTF-8 JSON content.</summary>
    /// <param name="payload">The object to serialize.</param>
    /// <returns>The HTTP string content.</returns>
    private static StringContent JsonBody(object payload) =>
        new(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
}
