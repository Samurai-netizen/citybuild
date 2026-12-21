using System.Net;
using CityBuilder.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>
/// Production startup invariants (M1-13 part B): the server starts cleanly with Production settings and hides dev endpoints, refuses
/// to start with missing secrets or development features enabled, and recognises the explicit <c>--migrate</c> CLI flag.
/// </summary>
/// <param name="factory">The in-memory server with placeholder settings; each test derives a Production host from it.</param>
public sealed class ProductionStartupTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>
    /// In Production with valid secrets and default settings, <c>/health</c> answers <c>200 Healthy</c> while dev-only endpoints
    /// (<c>/api/v1/auth/dev-login</c> and <c>/openapi/v1.json</c>) answer <c>404</c>.
    /// </summary>
    [Fact]
    public async Task Production_ValidSettings_ServesHealthAndHidesDevEndpoints()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using WebApplicationFactory<Program> production = factory.WithWebHostBuilder(host =>
            host.UseEnvironment(Environments.Production));
        using HttpClient client = production.CreateClient();

        using HttpResponseMessage health = await client.GetAsync(new Uri("/health", UriKind.Relative), cancellationToken);
        using HttpResponseMessage openApi = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), cancellationToken);
        using HttpResponseMessage devLogin = await client.PostAsync(
            new Uri("/api/v1/auth/dev-login", UriKind.Relative),
            new StringContent("{\"displayName\":\"dev1\"}", System.Text.Encoding.UTF8, "application/json"),
            cancellationToken);

        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("Healthy", await health.Content.ReadAsStringAsync(cancellationToken));
        Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, devLogin.StatusCode);
    }

    /// <summary>
    /// In Production, missing secrets or enabled development features stop startup with <see cref="OptionsValidationException"/>.
    /// </summary>
    /// <param name="key">The configuration key to override.</param>
    /// <param name="value">The invalid value for Production.</param>
    [Theory]
    [InlineData("ConnectionStrings:CityBuilder", "")]
    [InlineData("Auth:SigningKey", "")]
    [InlineData("Auth:SigningKey", "too-short-key")]
    [InlineData("Auth:DevLoginEnabled", "true")]
    [InlineData("Database:ApplyMigrationsAtStartup", "true")]
    [InlineData("Simulation:DevTimeScale", "10")]
    public void Production_MissingSecretOrDevFeature_RefusesToStart(string key, string value)
    {
        using WebApplicationFactory<Program> broken = factory.WithWebHostBuilder(host => host
            .UseEnvironment(Environments.Production)
            .UseSetting(key, value));

        Assert.Throws<OptionsValidationException>(() => broken.Services);
    }

    /// <summary><see cref="StartupMode.IsMigrateOnly"/> returns <see langword="true"/> only when <c>--migrate</c> is passed.</summary>
    /// <param name="args">The process arguments.</param>
    /// <param name="expected">Whether one-shot migration mode should be active.</param>
    [Theory]
    [InlineData(new string[] { "--migrate" }, true)]
    [InlineData(new string[] { "--urls", "http://0.0.0.0:8080", "--migrate" }, true)]
    [InlineData(new string[] { }, false)]
    [InlineData(new string[] { "--urls", "http://0.0.0.0:8080" }, false)]
    public void StartupMode_IsMigrateOnly_MatchesMigrateFlag(string[] args, bool expected) =>
        Assert.Equal(expected, StartupMode.IsMigrateOnly(args));
}
