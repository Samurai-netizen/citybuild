// Composition root of the server (core-instructions/03-architecture.md): hosting, logging, the server clock, service registration, request
// limits, authentication and the startup steps (content load; database settings and, in Development only, the migrations; the clock).

using System.Diagnostics;
using CityBuilder.Api.Auth;
using CityBuilder.Api.Content;
using CityBuilder.Api.Endpoints;
using CityBuilder.Api.Http;
using CityBuilder.Api.Metrics;
using CityBuilder.Api.OpenApi;
using CityBuilder.Api.Persistence;
using CityBuilder.Api.Time;
using CityBuilder.Application.Audit;
using CityBuilder.Application.Cities;
using CityBuilder.Application.Commands;
using CityBuilder.Application.Content;
using CityBuilder.Application.Operations;
using CityBuilder.Application.Players;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Simulation.Content;
using Microsoft.Extensions.Options;

// ISO 8601 in UTC (see UseUtcTimestamp), so log lines sort and parse the same way on every machine. A literal "Z"
// instead of "+00:00", because the JSON writer would turn the "+" into a six-character Unicode escape.
const string LogTimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

// The build-time OpenAPI document (BuildTimeDocument, M0-61) runs this file without secrets or a database, as Development: placeholder
// settings get the startup checks past. A real start is never that run.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = BuildTimeDocument.IsRunning ? Environments.Development : null,
});
if (BuildTimeDocument.IsRunning)
{
    builder.Configuration.AddInMemoryCollection(BuildTimeDocument.Settings);
}

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.UseUtcTimestamp = true;
    options.TimestampFormat = LogTimestampFormat;
});

// Every error is Problem Details with a code from the catalogue (core-instructions/05-api-contract.md): a body that doesn't bind throws
// BadHttpRequestException in every environment (by default only in Development, where the developer exception page would echo the
// request headers, the token included), and ApiExceptionHandler answers it and every other exception.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);

// What a request may send (core-instructions/07-security-model.md): no body above RequestLimits:MaxBodyBytes is read, and a JSON body that
// names a property twice is refused instead of read as its last value, so every reader of the body sees the same values.
builder.Services.AddRequestBodyLimit(builder.Configuration);
builder.Services.AddResponseHeaders();

// The trace id of every request is the server's own: no traceparent, tracestate or baggage header of the client is read (ServerTraceContext).
builder.Services.AddSingleton<DistributedContextPropagator>(new ServerTraceContext());
builder.Services.AddRateLimits(builder.Configuration);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.AddOpenApi(BearerSecurity.AddTo);
builder.Services.AddHealthChecks();

// The server clock is the only clock that drives game progress (core-instructions/02-principles.md, rule 3): the system clock, or in
// Development a fast one (Simulation:DevTimeScale; any other scale outside Development stops the start).
builder.Services.AddServerClock(builder.Configuration, builder.Environment);

// The player metrics (CR-0009): the session gap of session.start (Metrics:SessionGapSeconds, real time like the presence grace).
builder.Services.AddPlayerMetrics(builder.Configuration);

// The content is loaded and validated once (core-instructions/03-architecture.md, content pipeline).
builder.Services.AddOptions<ContentOptions>()
    .Bind(builder.Configuration.GetSection(ContentOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.FilePath), "Content:FilePath must name the content file.")
    .Validate(options => options.AdditionalFilePaths.All(path => !string.IsNullOrWhiteSpace(path)),
        "Content:AdditionalFilePaths cannot contain blank paths.")
    .ValidateOnStart();
builder.Services.AddSingleton<IContentProvider>(services =>
{
    ContentOptions options = services.GetRequiredService<IOptions<ContentOptions>>().Value;
    return new ContentProvider(ContentFileLoader.Load(options.GetFullFilePath()),
        options.GetAdditionalFullFilePaths().Select(ContentFileLoader.Load));
});

// The database (core-instructions/06-data-model.md). The connection string holds a password: user-secrets or the environment only.
builder.Services.AddOptions<DatabaseOptions>()
    .Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
    .Configure(options => options.ConnectionString =
        builder.Configuration.GetConnectionString(DatabaseOptions.ConnectionStringName) ?? string.Empty)
    .Validate(options => !string.IsNullOrWhiteSpace(options.ConnectionString),
        "ConnectionStrings:CityBuilder must hold the database connection string (user-secrets or the environment variable " +
        "ConnectionStrings__CityBuilder; docs/getting-started.md → Database).")
    .Validate(options => !options.ApplyMigrationsAtStartup || builder.Environment.IsDevelopment(),
        "Database:ApplyMigrationsAtStartup may be true only in Development; apply migrations elsewhere on purpose " +
        "(docs/how-to/add-migration.md).")
    .Validate(options => options.LockTimeoutMilliseconds is >= DatabaseOptions.MinLockTimeoutMilliseconds
            and <= DatabaseOptions.MaxLockTimeoutMilliseconds,
        $"Database:LockTimeoutMilliseconds must be between {DatabaseOptions.MinLockTimeoutMilliseconds} and " +
        $"{DatabaseOptions.MaxLockTimeoutMilliseconds}.")
    .ValidateOnStart();
builder.Services.AddCityBuilderPersistence(services =>
{
    DatabaseOptions options = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
    return new PersistenceSettings(options.ConnectionString, options.LockTimeoutMilliseconds);
});

// The access tokens: every /api/v1 endpoint needs one, and the acting player comes only from it (core-instructions/07-security-model.md).
builder.Services.AddCityBuilderAuthentication(builder.Configuration, builder.Environment);

// The use cases, scoped like the city transaction they run in (one per request). GET /city runs SettleCity; the command
// endpoints run every command through CommandPipeline.
builder.Services.AddScoped<SettleCity>();
builder.Services.AddScoped<CommandPipeline>();
builder.Services.AddScoped(services => FoundingRulesHeader.Read(services.GetRequiredService<IHttpContextAccessor>().HttpContext));
builder.Services.AddScoped<DevLogin>();
builder.Services.AddScoped<GuestAuth>();
builder.Services.AddScoped<RefreshSession>();
builder.Services.AddScoped<IssueRecoveryCode>();
builder.Services.AddScoped<RecoverAccount>();
builder.Services.AddScoped<DeleteAccount>();
builder.Services.AddScoped<PurgeDeletedAccounts>();
builder.Services.AddScoped<RecordClientError>();

// The ledger audit (M0-64) has no endpoint: the integration tests resolve it in a scope of their own and run it.
builder.Services.AddScoped<LedgerAuditor>();

var app = builder.Build();

// Load the content before the server accepts requests: an empty Content:FilePath or invalid content stops the start here, and the
// exception lists every error.
string contentFilePath = app.Services.GetRequiredService<IOptions<ContentOptions>>().Value.GetFullFilePath();
GameContent content = app.Services.GetRequiredService<IContentProvider>().Content;
ContentLog.ContentLoaded(app.Logger, content.ContentVersion, contentFilePath);

// Check the database settings before the server accepts requests, as for the content. In Development the pending migrations are
// applied now; the validation above keeps that from happening anywhere else, and the environment check repeats the rule here.
DatabaseOptions database = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
if (database.ApplyMigrationsAtStartup && app.Environment.IsDevelopment())
{
    IReadOnlyList<string> appliedMigrations = await DatabaseMigrator.MigrateAsync(app.Services, app.Lifetime.ApplicationStopping);
    string appliedList = appliedMigrations.Count == 0 ? "none" : string.Join(", ", appliedMigrations);
    DatabaseLog.MigrationsApplied(app.Logger, appliedMigrations.Count, appliedList);
}

// Build the clock before the server accepts requests, as for the database: a time scale out of range, or other than 1 outside Development,
// stops the start here. A fast clock is logged as a warning.
TimeProvider clock = app.Services.GetRequiredService<TimeProvider>();
int timeScale = ServerClock.TimeScaleOf(clock);
if (timeScale > 1)
{
    string serverTimeUtc = clock.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);
    ClockLog.ScaledClock(app.Logger, timeScale, serverTimeUtc);
}

// Check the authentication settings before the server accepts requests, as for the database: a missing or short signing key, or the dev
// login on outside Development, stops the start here.
AuthOptions auth = app.Services.GetRequiredService<IOptions<AuthOptions>>().Value;

// Explicit one-shot migration mode (`--migrate`, M1-13): applies pending migrations on purpose and exits without starting Kestrel.
// Startup configuration validation above still runs first so broken environment files fail before touching the database.
if (StartupMode.IsMigrateOnly(args))
{
    IReadOnlyList<string> appliedMigrations = await DatabaseMigrator.MigrateAsync(app.Services, app.Lifetime.ApplicationStopping);
    string appliedList = appliedMigrations.Count == 0 ? "none" : string.Join(", ", appliedMigrations);
    DatabaseLog.MigrationsApplied(app.Logger, appliedMigrations.Count, appliedList);
    return;
}

// The response headers first, so every answer has them. Then the client version's log scope, so every line of the request has it. Then the
// exception handler, so it answers whatever the rest of the pipeline throws; the status code pages next, so an empty 404, 405 or
// 415 gets a Problem Details body too (without a code: the catalogue has none for them) and Kestrel's 413 is the contract's 400. Then the
// body limit, so a body above it is refused before the token is checked or anything reads the body.
app.UseResponseHeaders();
app.UseClientVersionLogScope();
app.UseExceptionHandler();
app.UseStatusCodeProblems();
app.UseRequestBodyLimit();
app.UseAuthentication();
app.UseAuthorization();

// After the token check, which gives it the player to count for: a request with no working token is 401 and counts against nothing.
app.UseRateLimits();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// GET in the contract, HEAD for a load balancer: any other method is 405, as on every other path.
app.MapHealthChecks("/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]));

// The game API. Every endpoint of the group requires an access token unless it opts out; the acting player comes only from the token.
RouteGroupBuilder api = app.MapGroup("/api/v1").RequireAuthorization();

// The dev login lets anyone in by name alone: mapped only in Development with Auth:DevLoginEnabled on (the start refuses the setting
// anywhere else), so in Production the path answers 404.
if (auth.DevLoginEnabled && app.Environment.IsDevelopment())
{
    api.MapDevLogin();
}

// Guest registration, refresh, and recovery (M1-12): mapped in every environment, AllowAnonymous, rate-limited.
api.MapGuestAuth();
api.MapAccountEndpoints();

// The game endpoints: all of them require the token.
api.MapContent();
api.MapCity();
api.MapCommands();
api.MapClientErrors();

app.Run();
