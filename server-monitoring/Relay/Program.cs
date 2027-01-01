// Entry point for the Relay monitoring service.
using System.Net;
using System.Security.Cryptography;

namespace Relay;

/// <summary>Starts Relay and configures its HTTP surface.</summary>
public static class Program
{
    /// <summary>Runs the web service until shutdown.</summary>
    public static Task Main(string[] args) => Create(args).RunAsync();

    /// <summary>Creates the service for production or a fixture-backed HTTP check.</summary>
    public static WebApplication Create(string[] args, CpuSeries? series = null, ActivityHistory? activity = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
        string? configuredToken = builder.Configuration["Relay:AccessToken"];
        if (configuredToken is not { Length: 64 } || !configuredToken.All(char.IsAsciiHexDigit))
        {
            throw new InvalidOperationException("Set Relay__AccessToken to 64 hexadecimal characters.");
        }

        int port = builder.Configuration.GetValue("Relay:Port", 7091);
        byte[] expected = Convert.FromHexString(configuredToken);
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(series ?? new CpuSeries());
        builder.Services.AddSingleton<MetricModule>(CpuMetric.Create);
        builder.Services.AddSingleton(_ => DbQueryMetric.Create());
        builder.Services.AddSingleton<MetricCatalog>();
        string? activityService = builder.Configuration["Relay:ActivityService"];
        if (activity is not null || !string.IsNullOrWhiteSpace(activityService))
        {
            builder.Services.AddSingleton(activity ?? new ActivityHistory(
                builder.Configuration["Relay:ActivityDirectory"] ?? "activity-history", TimeProvider.System.GetUtcNow()));
            RegisterActivity(builder.Services, ActivityMetric.Players, "players", "Players online",
                "Distinct non-dev players who sent a game command in the previous five minutes.");
            RegisterActivity(builder.Services, ActivityMetric.RollingPeak, "peak", "24h peak",
                "Highest observed active-player count in the trailing 24 hours.");
            RegisterActivity(builder.Services, ActivityMetric.UtcPeak, "daily", "Daily peak players",
                "Highest observed active-player count since UTC midnight.");
            if (activity is null)
            {
                builder.Services.AddSingleton(new ActivitySource(activityService!));
                builder.Services.AddHostedService<ActivitySampler>();
            }
        }
        string alertFile = builder.Configuration["Relay:AlertFile"] ?? "relay-alerts.json";
        builder.Services.AddSingleton(provider => new AlertStore(alertFile, provider.GetRequiredService<MetricCatalog>()));
        string? uiOrigin = builder.Configuration["Relay:UiOrigin"];
        if (uiOrigin is not null && (!Uri.TryCreate(uiOrigin, UriKind.Absolute, out Uri? ui) || !ui.IsLoopback ||
            ui.Scheme != "http" || ui.Host is not ("localhost" or "127.0.0.1") || ui.GetLeftPart(UriPartial.Authority) != uiOrigin))
        {
            throw new InvalidOperationException("Set Relay:UiOrigin to the exact HTTP origin of the loopback workspace.");
        }

        if (uiOrigin is not null)
        {
            builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins(uiOrigin)
                .WithMethods("GET", "POST", "PUT", "DELETE").WithHeaders("Authorization", "Content-Type")));
        }

        if (series is null)
        {
            builder.Services.AddHostedService<CpuSampler>();
            builder.Services.AddHostedService<AlertSampler>();
        }

        WebApplication app = builder.Build();
        _ = app.Services.GetRequiredService<MetricCatalog>();
        app.Use(async (context, next) =>
        {
            if (context.Request.Host.Host is not ("127.0.0.1" or "localhost"))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            context.Response.Headers.ContentSecurityPolicy =
                "default-src 'self'; connect-src 'self' http://127.0.0.1:* http://localhost:*; base-uri 'none'; frame-ancestors 'none'; form-action 'self'; object-src 'none'";
            context.Response.Headers.XContentTypeOptions = "nosniff";
            await next(context);
        });
        if (uiOrigin is not null)
        {
            app.UseCors();
        }

        app.UseDefaultFiles();
        app.UseStaticFiles();
        RouteGroupBuilder api = app.MapGroup("/api");
        api.AddEndpointFilter(async (invocation, next) =>
        {
            HttpContext context = invocation.HttpContext;
            context.Response.Headers.CacheControl = "no-store";
            if (!HasAccess(context.Request, expected))
            {
                context.Response.Headers.WWWAuthenticate = "Bearer";
                return Results.Unauthorized();
            }

            return await next(invocation);
        });
        api.MapGet("/cpu", (CpuSeries history, TimeProvider clock) =>
            Results.Ok(new { sampleSeconds = CpuSeries.SampleSeconds, samples = history.Read(clock.GetUtcNow()) }));
        api.MapGet("/metrics", (MetricCatalog catalog) => Results.Ok(catalog.Definitions()));
        api.MapGet("/metrics/{id}", (string id, int? hours, MetricCatalog catalog, TimeProvider clock) =>
        {
            if (hours is not (null or 1 or 24 or 720))
            {
                return Results.BadRequest();
            }

            return catalog.Read(id, clock.GetUtcNow(), hours ?? 1) is { } data ? Results.Ok(data) : Results.NotFound();
        });

        api.MapGet("/alerts", (AlertStore alerts) => Results.Ok(alerts.Read()));
        api.MapPost("/alerts/rules", (AlertRule rule, AlertStore alerts) =>
            alerts.Save(Guid.Empty, rule) is { } saved ? Results.Ok(saved) : Results.BadRequest());
        api.MapPut("/alerts/rules/{id:guid}", (Guid id, AlertRule rule, AlertStore alerts) =>
            alerts.Save(id, rule) is { } saved ? Results.Ok(saved) : Results.BadRequest());
        api.MapDelete("/alerts/rules/{id:guid}", (Guid id, AlertStore alerts) =>
            alerts.Remove(id) ? Results.NoContent() : Results.NotFound());
        api.MapPost("/alerts/events/{id:guid}/acknowledge", (Guid id, AlertStore alerts) =>
            alerts.Acknowledge(id) ? Results.NoContent() : Results.NotFound());
        return app;
    }

    /// <summary>Registers a bounded history view over the same shared player counts.</summary>
    private static void RegisterActivity(IServiceCollection services, ActivityMetric metric, string id, string name, string description)
    {
        services.AddSingleton(provider =>
        {
            ActivityHistory history = provider.GetRequiredService<ActivityHistory>();
            return new MetricModule(
                new MetricDefinition(id, 1, name, "", description, "Game command activity", "live", 60,
                    ["latest", "max"], "line", [new(1, 1), new(2, 1), new(2, 2)], [1, 24, 720]),
                now => history.Read(metric, now, 1), (now, hours) => history.Read(metric, now, hours));
        });
    }

    /// <summary>Checks the only accepted credential from a request's bearer header.</summary>
    private static bool HasAccess(HttpRequest request, byte[] expected)
    {
        string authorization = request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (authorization.Length != prefix.Length + 64 || !authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Span<byte> supplied = stackalloc byte[32];
        return Convert.FromHexString(authorization.AsSpan(prefix.Length), supplied, out _, out _) == System.Buffers.OperationStatus.Done
            && CryptographicOperations.FixedTimeEquals(supplied, expected);
    }
}
