// Entry point for the Relay monitoring service.
using Microsoft.AspNetCore.Builder;

namespace Relay;

/// <summary>Starts Relay and configures its HTTP surface.</summary>
public static class Program
{
    /// <summary>Runs the web service until shutdown.</summary>
    public static Task Main(string[] args) => Create(args).RunAsync();

    /// <summary>Creates the service for production or a fixture-backed HTTP check.</summary>
    public static WebApplication Create(string[] args, CpuSeries? series = null) =>
        WebApplication.CreateBuilder(args).Build();
}
