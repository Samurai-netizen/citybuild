using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using CityBuilder.IntegrationTests.Postgres;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Networks;
using Testcontainers.PostgreSql;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>
/// End-to-end Docker image verification (M1-13 part B): builds the repository <c>Dockerfile</c>, applies migrations via <c>--migrate</c>
/// against a real <c>postgres:18.6</c> container, verifies Production startup, <c>/health</c>, hidden dev endpoints, and guest city
/// flow, and verifies the container refuses to start with a missing secret or dev feature enabled.
/// </summary>
[Trait("Category", "Integration")]
public sealed class ContainerImageTests
{
    /// <summary>A valid 48-character signing key used only inside the ephemeral test container.</summary>
    private const string _testSigningKey = "m1-13-container-test-signing-key-with-plenty-of-entropy-123456";

    /// <summary>
    /// Builds the production API Docker image, migrates a fresh PostgreSQL 18.6 database with <c>--migrate</c>, starts the container
    /// with Production configuration, verifies <c>/health</c> and a live guest city request, and confirms misconfigured containers fail.
    /// </summary>
    [Fact]
    public async Task Container_ProductionConfiguration_MigratesServesHealthAndRefusesMisconfiguration()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string repoRoot = FindRepositoryRoot();
        string dockerfilePath = Path.Combine(repoRoot, "Dockerfile");
        Assert.True(File.Exists(dockerfilePath), $"Missing Dockerfile at {dockerfilePath}");

        string tag = $"citybuilder-api-test:{Guid.NewGuid():N}";
        string networkName = $"citybuilder-net-{Guid.NewGuid():N}";
        string dbAlias = "postgres";
        string apiContainerName = $"citybuilder-api-{Guid.NewGuid():N}";

        await using INetwork network = new NetworkBuilder().WithName(networkName).Build();
        await network.CreateAsync(cancellationToken);

        await using PostgreSqlContainer postgres = new PostgreSqlBuilder(PostgresServer.Image)
            .WithDatabase("citybuilder")
            .WithUsername("citybuilder")
            .WithPassword("test_password_only")
            .WithNetwork(network)
            .WithNetworkAliases(dbAlias)
            .Build();
        await postgres.StartAsync(cancellationToken);

        string connectionString = $"Host={dbAlias};Port=5432;Database=citybuilder;Username=citybuilder;Password=test_password_only";

        try
        {
            CommandResult build = await RunDockerAsync(
                ["build", "-f", dockerfilePath, "-t", tag, repoRoot],
                TimeSpan.FromMinutes(8),
                cancellationToken);
            Assert.True(build.ExitCode == 0, $"docker build failed (exit {build.ExitCode}):\n{build.Stderr}\n{build.Stdout}");

            // 1. Apply migrations explicitly with --migrate in Production mode.
            CommandResult migrate = await RunDockerAsync(
                [
                    "run", "--rm",
                    "--network", networkName,
                    "-e", "ASPNETCORE_ENVIRONMENT=Production",
                    "-e", $"ConnectionStrings__CityBuilder={connectionString}",
                    "-e", $"Auth__SigningKey={_testSigningKey}",
                    tag, "--migrate",
                ],
                TimeSpan.FromMinutes(2),
                cancellationToken);
            Assert.True(migrate.ExitCode == 0, $"--migrate container failed (exit {migrate.ExitCode}):\n{migrate.Stderr}\n{migrate.Stdout}");

            // 2. Refuse to start with missing Auth__SigningKey.
            CommandResult missingSecret = await RunDockerAsync(
                [
                    "run", "--rm",
                    "--network", networkName,
                    "-e", "ASPNETCORE_ENVIRONMENT=Production",
                    "-e", $"ConnectionStrings__CityBuilder={connectionString}",
                    tag,
                ],
                TimeSpan.FromSeconds(30),
                cancellationToken);
            Assert.NotEqual(0, missingSecret.ExitCode);

            // 3. Refuse to start with dev login enabled in Production.
            CommandResult devFeatureOn = await RunDockerAsync(
                [
                    "run", "--rm",
                    "--network", networkName,
                    "-e", "ASPNETCORE_ENVIRONMENT=Production",
                    "-e", $"ConnectionStrings__CityBuilder={connectionString}",
                    "-e", $"Auth__SigningKey={_testSigningKey}",
                    "-e", "Auth__DevLoginEnabled=true",
                    tag,
                ],
                TimeSpan.FromSeconds(30),
                cancellationToken);
            Assert.NotEqual(0, devFeatureOn.ExitCode);

            // 4. Start the Production API container and verify /health, hidden dev endpoints, and a real guest city flow.
            CommandResult runApi = await RunDockerAsync(
                [
                    "run", "-d",
                    "--name", apiContainerName,
                    "--network", networkName,
                    "-p", "127.0.0.1:0:8080",
                    "-e", "ASPNETCORE_ENVIRONMENT=Production",
                    "-e", $"ConnectionStrings__CityBuilder={connectionString}",
                    "-e", $"Auth__SigningKey={_testSigningKey}",
                    tag,
                ],
                TimeSpan.FromSeconds(30),
                cancellationToken);
            Assert.True(runApi.ExitCode == 0, $"Starting API container failed: {runApi.Stderr}");

            CommandResult portLookup = await RunDockerAsync(["port", apiContainerName, "8080/tcp"], TimeSpan.FromSeconds(10), cancellationToken);
            Assert.True(portLookup.ExitCode == 0, $"Looking up published port failed: {portLookup.Stderr}");
            string hostPort = portLookup.Stdout.Trim().Split('\n')[0].Trim();
            Uri baseAddress = new($"http://{hostPort}");

            using HttpClient http = new() { BaseAddress = baseAddress, Timeout = TimeSpan.FromSeconds(5) };
            HttpResponseMessage? health = await WaitForHealthAsync(http, TimeSpan.FromSeconds(30), cancellationToken);
            Assert.NotNull(health);
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            Assert.Equal("Healthy", await health.Content.ReadAsStringAsync(cancellationToken));

            using HttpResponseMessage devLogin = await http.PostAsync(
                new Uri("/api/v1/auth/dev-login", UriKind.Relative),
                new StringContent("{\"displayName\":\"dev1\"}", Encoding.UTF8, "application/json"),
                cancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, devLogin.StatusCode);

            using HttpResponseMessage openApi = await http.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative), cancellationToken);
            Assert.Equal(HttpStatusCode.NotFound, openApi.StatusCode);

            using HttpResponseMessage guestAuth = await http.PostAsync(
                new Uri("/api/v1/auth/guest", UriKind.Relative),
                new StringContent("{\"installSecret\":\"0123456789abcdef0123456789abcdef0123456789abcdef\"}", Encoding.UTF8, "application/json"),
                cancellationToken);
            Assert.Equal(HttpStatusCode.OK, guestAuth.StatusCode);
            using JsonDocument guestDoc = JsonDocument.Parse(await guestAuth.Content.ReadAsStringAsync(cancellationToken));
            string token = guestDoc.RootElement.GetProperty("accessToken").GetString()!;

            using HttpRequestMessage cityRequest = new(HttpMethod.Get, "/api/v1/city");
            cityRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using HttpResponseMessage cityResponse = await http.SendAsync(cityRequest, cancellationToken);
            Assert.Equal(HttpStatusCode.OK, cityResponse.StatusCode);
        }
        finally
        {
            await RunDockerAsync(["rm", "-f", apiContainerName], TimeSpan.FromSeconds(15), CancellationToken.None);
            await RunDockerAsync(["rmi", "-f", tag], TimeSpan.FromSeconds(15), CancellationToken.None);
        }
    }

    /// <summary>Polls <c>GET /health</c> until the container responds or the timeout elapses.</summary>
    /// <param name="http">The HTTP client bound to the container's published port.</param>
    /// <param name="timeout">Maximum time to wait for the container to begin listening.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <param name="retryDelay">Delay between retry attempts; defaults to 250 ms.</param>
    /// <returns>The first HTTP response received, or <see langword="null"/> on timeout.</returns>
    internal static async Task<HttpResponseMessage?> WaitForHealthAsync(
        HttpClient http, TimeSpan timeout, CancellationToken cancellationToken, TimeSpan? retryDelay = null)
    {
        TimeSpan delay = retryDelay ?? TimeSpan.FromMilliseconds(250);
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                return await http.GetAsync(new Uri("/health", UriKind.Relative), cancellationToken);
            }
            catch (HttpRequestException)
            {
                await Task.Delay(delay, cancellationToken);
            }
        }

        return null;
    }

    /// <summary>Walks upward from the test binary directory to locate the repository root (<c>AGENTS.md</c>).</summary>
    /// <returns>The absolute path to the repository root.</returns>
    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "AGENTS.md")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing AGENTS.md.");
    }

    /// <summary>Runs a <c>docker</c> CLI command and captures its exit code, stdout, and stderr.</summary>
    /// <param name="arguments">Arguments passed to <c>docker</c>.</param>
    /// <param name="timeout">Maximum duration before killing the process.</param>
    /// <param name="cancellationToken">Cancels the command.</param>
    /// <returns>The exit code and captured streams.</returns>
    private static async Task<CommandResult> RunDockerAsync(
        IReadOnlyList<string> arguments, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using Process process = new()
        {
            StartInfo = new ProcessStartInfo("docker")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            },
        };
        foreach (string arg in arguments)
        {
            process.StartInfo.ArgumentList.Add(arg);
        }

        process.Start();
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        linked.CancelAfter(timeout);

        try
        {
            await process.WaitForExitAsync(linked.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            process.Kill(entireProcessTree: true);
            return new CommandResult(-1, await stdoutTask, "Timed out waiting for docker command.");
        }

        return new CommandResult(process.ExitCode, await stdoutTask, await stderrTask);
    }

    /// <summary>Captured outcome of a subprocess invocation.</summary>
    /// <param name="ExitCode">Process exit code.</param>
    /// <param name="Stdout">Captured standard output.</param>
    /// <param name="Stderr">Captured standard error.</param>
    internal sealed record CommandResult(int ExitCode, string Stdout, string Stderr);

    /// <summary>Tracks named test containers and the built image tag so every container is force-removed on exit or abort.</summary>
    /// <param name="imageTag">The built Docker image tag to remove on disposal.</param>
    /// <param name="runDocker">Delegate that invokes the Docker CLI.</param>
    internal sealed class ContainerCleanupScope(
        string imageTag,
        Func<IReadOnlyList<string>, TimeSpan, CancellationToken, Task<CommandResult>> runDocker) : IAsyncDisposable
    {
        /// <summary>Runs a named container with <c>--rm</c> and tracks it for forced cleanup on timeout or abort.</summary>
        /// <param name="containerName">Unique Docker container name.</param>
        /// <param name="runOptionsAndCommand">Arguments placed after <c>docker run --rm --name &lt;name&gt;</c>.</param>
        /// <param name="timeout">Maximum duration before killing the CLI invocation.</param>
        /// <param name="cancellationToken">Cancels the container run.</param>
        /// <returns>The Docker command result.</returns>
        public Task<CommandResult> RunNamedAsync(
            string containerName,
            IReadOnlyList<string> runOptionsAndCommand,
            TimeSpan timeout,
            CancellationToken cancellationToken)
        {
            _ = (imageTag, runDocker, containerName, runOptionsAndCommand, timeout, cancellationToken);
            throw new NotImplementedException();
        }

        /// <summary>Force-removes every tracked container and then removes the built image tag.</summary>
        /// <returns>Completes after best-effort cleanup finishes.</returns>
        public ValueTask DisposeAsync() => throw new NotImplementedException();
    }
}
