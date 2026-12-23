using System.Net;
using static CityBuilder.IntegrationTests.Operations.ContainerImageTests;

namespace CityBuilder.IntegrationTests.Operations;

/// <summary>
/// Fast regression tests for <see cref="ContainerImageTests"/> container cleanup and cold-start health polling, verifying
/// that timed-out or aborted containers are named and force-removed and transient HTTP timeouts are retried.
/// </summary>
public sealed class ContainerImageCleanupTests
{
    /// <summary>
    /// Verifies that <see cref="ContainerCleanupScope"/> passes <c>--rm --name</c> to every container run, immediately
    /// force-removes a timed-out container, and cleans up every tracked container and the image tag even if one removal fails.
    /// </summary>
    [Fact]
    public async Task CleanupScope_WhenContainerTimesOutOrAborts_ForceRemovesAllNamedContainersAndImage()
    {
        List<string[]> calls = [];

        // Records every Docker CLI invocation and simulates one timed-out container and one failing rm -f.
        Task<CommandResult> FakeDocker(IReadOnlyList<string> args, TimeSpan timeout, CancellationToken ct)
        {
            string[] copy = [.. args];
            calls.Add(copy);

            if (copy is ["run", ..] && copy.Contains("hanging-case"))
            {
                return Task.FromResult(new CommandResult(-1, string.Empty, "Timed out waiting for docker command."));
            }

            if (copy is ["rm", "-f", "citybuilder-migrate"])
            {
                throw new InvalidOperationException("Simulated rm failure for first container.");
            }

            return Task.FromResult(new CommandResult(0, string.Empty, string.Empty));
        }

        await using (var scope = new ContainerCleanupScope("citybuilder-api-test:tag1", FakeDocker))
        {
            CommandResult ok = await scope.RunNamedAsync(
                "citybuilder-migrate",
                ["--network", "net1", "citybuilder-api-test:tag1", "--migrate"],
                TimeSpan.FromSeconds(10),
                TestContext.Current.CancellationToken);
            Assert.Equal(0, ok.ExitCode);

            CommandResult timedOut = await scope.RunNamedAsync(
                "citybuilder-missing-secret",
                ["--network", "net1", "citybuilder-api-test:tag1", "hanging-case"],
                TimeSpan.FromSeconds(10),
                TestContext.Current.CancellationToken);
            Assert.Equal(-1, timedOut.ExitCode);
        }

        string[][] runCalls = [.. calls.Where(args => args.Length > 0 && args[0] == "run")];
        Assert.Equal(2, runCalls.Length);
        Assert.All(runCalls, args =>
        {
            Assert.Contains("--rm", args);
            Assert.Contains("--name", args);
        });

        Assert.Contains(calls, args => args.SequenceEqual(["rm", "-f", "citybuilder-migrate"]));
        Assert.Contains(calls, args => args.SequenceEqual(["rm", "-f", "citybuilder-missing-secret"]));
        Assert.Contains(calls, args => args.SequenceEqual(["rmi", "-f", "citybuilder-api-test:tag1"]));
    }

    /// <summary>
    /// Verifies that <see cref="ContainerCleanupScope"/> still tracks and force-removes a container if the Docker runner
    /// throws <see cref="OperationCanceledException"/> before returning.
    /// </summary>
    [Fact]
    public async Task CleanupScope_WhenRunIsCancelled_StillForceRemovesTrackedContainer()
    {
        List<string[]> calls = [];

        // Simulates an aborted docker run that throws OperationCanceledException before returning.
        Task<CommandResult> FakeDocker(IReadOnlyList<string> args, TimeSpan timeout, CancellationToken ct)
        {
            string[] copy = [.. args];
            calls.Add(copy);
            if (copy is ["run", ..])
            {
                throw new OperationCanceledException("Test aborted mid-run.");
            }

            return Task.FromResult(new CommandResult(0, string.Empty, string.Empty));
        }

        await Assert.ThrowsAsync<OperationCanceledException>(async () =>
        {
            await using var scope = new ContainerCleanupScope("citybuilder-api-test:tag2", FakeDocker);
            await scope.RunNamedAsync(
                "citybuilder-dev-enabled",
                ["--network", "net1", "citybuilder-api-test:tag2"],
                TimeSpan.FromSeconds(10),
                TestContext.Current.CancellationToken);
        });

        Assert.Contains(calls, args => args.SequenceEqual(["rm", "-f", "citybuilder-dev-enabled"]));
        Assert.Contains(calls, args => args.SequenceEqual(["rmi", "-f", "citybuilder-api-test:tag2"]));
    }

    /// <summary>
    /// Verifies that <see cref="WaitForHealthAsync"/> retries a transient per-request timeout (<see cref="TaskCanceledException"/>)
    /// when the caller token is not cancelled and returns the subsequent healthy response.
    /// </summary>
    [Fact]
    public async Task WaitForHealthAsync_TransientRequestTimeout_RetriesUntilHealthy()
    {
        int attempts = 0;
        using var handler = new StubHttpHandler(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new TaskCanceledException("Simulated cold-start HTTP client timeout.");
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("Healthy") };
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://127.0.0.1:8080") };

        using HttpResponseMessage? response = await WaitForHealthAsync(
            http,
            TimeSpan.FromSeconds(5),
            TestContext.Current.CancellationToken,
            retryDelay: TimeSpan.FromMilliseconds(1));

        Assert.NotNull(response);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, attempts);
    }

    /// <summary>Verifies that <see cref="WaitForHealthAsync"/> propagates cancellation immediately when the caller cancels.</summary>
    [Fact]
    public async Task WaitForHealthAsync_CallerCancelled_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        using var handler = new StubHttpHandler(ct =>
        {
            cts.Cancel();
            throw new TaskCanceledException("Caller cancelled.", null, ct);
        });
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://127.0.0.1:8080") };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            WaitForHealthAsync(http, TimeSpan.FromSeconds(5), cts.Token, retryDelay: TimeSpan.FromMilliseconds(1)));
    }

    /// <summary>Minimal delegating handler for testing <see cref="WaitForHealthAsync"/> without network sockets.</summary>
    /// <param name="respond">Factory producing a response or throwing a simulated failure.</param>
    private sealed class StubHttpHandler(Func<CancellationToken, HttpResponseMessage> respond) : HttpMessageHandler
    {
        /// <inheritdoc />
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(cancellationToken));
    }
}
