// Runs fixture and HTTP checks for the CPU widget's data source.
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Relay;

DateTimeOffset start = new(2026, 12, 29, 0, 0, 0, TimeSpan.Zero);

Check("CPU accounting and gaps", () =>
{
    CpuSeries series = new();
    series.Record(start, "cpu  100 0 30 500 10 5 5 0 20 0");
    series.Record(start.AddSeconds(15), "cpu  140 0 50 530 20 5 5 0 40 0");
    series.Record(start.AddSeconds(30), null);
    series.Record(start.AddSeconds(45), "cpu  180 0 50 550 20 5 5 0 40 0");
    series.Record(start.AddSeconds(60), "cpu  1 0 1 2 0 0 0 0 0 0");
    series.Record(start.AddSeconds(75), "cpu  11 0 1 12 0 0 0 0 0 0");
    series.Record(start.AddSeconds(90), "cpu  11 0 1 12 0 0 0 0 0 0");
    series.Record(start.AddSeconds(105), "cpu0  12 0 1 12 0 0 0 0 0 0");
    CpuSample[] samples = series.Read(start.AddSeconds(105));
    Require(samples.Select(sample => sample.BusyPercent).SequenceEqual(
        new double?[] { null, 60, null, null, null, 50, null, null }), "Expected percentages with explicit gaps.");
    Require(samples[1].At == start.AddSeconds(15), "The interval must carry its observation time.");
});

Check("One-hour history and sample cap", () =>
{
    CpuSeries series = new();
    for (int i = 0; i <= 250; i++)
    {
        series.Record(start.AddSeconds(i * 15), "cpu  10 0 10 10 0 0 0 0");
    }

    CpuSample[] samples = series.Read(start.AddSeconds(250 * 15));
    Require(samples.Length == 240, "Expected 240 readings in the trailing hour.");
    Require(samples[0].At == start.AddSeconds(11 * 15), "Old samples must expire at the boundary.");
    Require(series.Read(start.AddHours(3)).Length == 0, "Expired samples must not be served.");
});

await CheckAsync("Authenticated loopback endpoint", async () =>
{
    CpuSeries series = new();
    DateTimeOffset now = TimeProvider.System.GetUtcNow();
    series.Record(now.AddSeconds(-15), "cpu  10 0 10 10 0 0 0 0");
    series.Record(now, "cpu  20 0 10 20 0 0 0 0");
    string token = new('a', 64);
    Environment.SetEnvironmentVariable("Relay__AccessToken", token);
    Environment.SetEnvironmentVariable("Relay__Port", "0");
    await using var app = Relay.Program.Create([], series);
    await app.StartAsync();
    var feature = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
    Uri address = new(feature.Addresses.Single());
    Require(address.Host == "127.0.0.1", "Relay must listen on IPv4 loopback.");
    using HttpClient client = new() { BaseAddress = address };
    using var denied = await client.GetAsync("/api/cpu");
    Require(denied.StatusCode == HttpStatusCode.Unauthorized, "Missing credentials must be rejected.");
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('b', 64));
    using var incorrect = await client.GetAsync("/api/cpu");
    Require(incorrect.StatusCode == HttpStatusCode.Unauthorized, "Wrong credentials must be rejected.");
    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    using var response = await client.GetAsync("/api/cpu");
    Require(response.IsSuccessStatusCode, "The authenticated request must succeed.");
    Require(response.Headers.CacheControl?.NoStore == true, "Telemetry must not enter the HTTP cache.");
    using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Require(body.RootElement.GetProperty("samples")[1].GetProperty("busyPercent").GetDouble() == 50,
        "Expected the fixture reading through HTTP.");
    Require(body.RootElement.GetProperty("sampleSeconds").GetInt32() == 15, "Expected a 15-second cadence.");
});

await CheckAsync("Private catalog discovers CPU and fixture-backed query time", async () =>
{
    await using var app = Relay.Program.Create([], new CpuSeries());
    await app.StartAsync();
    var feature = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
    using HttpClient client = new() { BaseAddress = new Uri(feature.Addresses.Single()) };
    using var denied = await client.GetAsync("/api/metrics");
    Require(denied.StatusCode == HttpStatusCode.Unauthorized, "The catalog must require a token.");
    using var deniedSeries = await client.GetAsync("/api/metrics/db-query");
    Require(deniedSeries.StatusCode == HttpStatusCode.Unauthorized, "The fixture series must also require a token.");

    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('a', 64));
    using JsonDocument catalog = JsonDocument.Parse(await client.GetStringAsync("/api/metrics"));
    var definitions = catalog.RootElement.EnumerateArray().ToDictionary(metric => metric.GetProperty("id").GetString()!);
    Require(definitions.Keys.Order().SequenceEqual(new[] { "cpu", "db-query" }), "Expected both registered metrics.");
    JsonElement query = definitions["db-query"];
    Require(query.GetProperty("unit").GetString() == "ms" && query.GetProperty("mode").GetString() == "sample",
        "Database query time must use milliseconds and be labeled as a sample.");
    Require(query.GetProperty("version").GetInt32() == 1 &&
        query.GetProperty("sampleSeconds").GetInt32() == 15 &&
        query.GetProperty("supportedSizes").GetArrayLength() > 0 &&
        query.GetProperty("allowedAggregations").GetArrayLength() > 0 &&
        query.GetProperty("defaultChart").GetString() == "line",
        "Expected the metadata needed to build a picker.");

    using JsonDocument fixture = JsonDocument.Parse(await client.GetStringAsync("/api/metrics/db-query"));
    Require(fixture.RootElement.GetProperty("state").GetString() == "available", "Fixture should be available.");
    var readings = fixture.RootElement.GetProperty("samples").EnumerateArray().ToArray();
    Require(readings.Length >= 3 && readings[1].GetProperty("value").ValueKind == JsonValueKind.Null &&
        readings[^1].GetProperty("value").GetDouble() == 26, "Expected fixture samples with a gap.");
    Require(readings[0].GetProperty("at").GetDateTimeOffset() < readings[^1].GetProperty("at").GetDateTimeOffset(),
        "Expected ordered timestamps.");

    using JsonDocument emptyCpu = JsonDocument.Parse(await client.GetStringAsync("/api/metrics/cpu"));
    Require(emptyCpu.RootElement.GetProperty("state").GetString() == "missing", "An empty CPU series should be missing.");
    using var missing = await client.GetAsync("/api/metrics/unknown");
    Require(missing.StatusCode == HttpStatusCode.NotFound, "Unknown IDs must return 404.");
});

Check("Activity history survives restart and preserves gaps, zero and UTC peaks", () =>
{
    string directory = Directory.CreateTempSubdirectory("relay-activity-").FullName;
    try
    {
        ActivityHistory history = new(directory, start);
        history.Record(start.AddMinutes(-1), 9);
        history.Record(start, 0);
        history.Record(start.AddMinutes(2), 3);
        history.Record(start.AddMinutes(2), 42);
        history.Record(start.AddMinutes(3), null);
        history = new ActivityHistory(directory, start.AddMinutes(3));
        DateTimeOffset now = start.AddMinutes(3);
        Require(history.Read(ActivityMetric.Players, now, 1).Select(sample => sample.Value)
            .SequenceEqual(new double?[] { 9, 0, null, 3, null }), "Expected gap and zero to remain distinct across restart.");
        Require(history.Read(ActivityMetric.UtcPeak, now, 1).Select(sample => sample.Value)
            .SequenceEqual(new double?[] { 9, 0, null, 3, null }), "Midnight must reset the daily peak.");
        Require(history.Read(ActivityMetric.RollingPeak, now, 1).Select(sample => sample.Value)
            .SequenceEqual(new double?[] { 9, 9, null, 9, null }), "Rolling peak must cross midnight.");

        history.Record(start.AddMinutes(1438), 1);
        history.Record(start.AddMinutes(1439), 2);
        Require(history.Read(ActivityMetric.RollingPeak, start.AddMinutes(1438), 1)[^1].Value == 9,
            "The 1439th previous minute must still be included.");
        Require(history.Read(ActivityMetric.RollingPeak, start.AddMinutes(1439), 1)[^1].Value == 3,
            "The 1440th previous minute must expire exactly at the boundary.");
        Require(history.Read(ActivityMetric.Players, start.AddMinutes(1439), 24).Length <= 289,
            "A 24-hour response must use five-minute buckets.");
        Require(history.Read(ActivityMetric.Players, start.AddMinutes(1439), 720).Length <= 721,
            "A 30-day response must use hourly buckets.");
        history.Record(start.AddDays(36), 4);
        Require(Directory.GetFiles(directory).Length == 1, "Expired history files must be removed.");
    }
    finally
    {
        Directory.Delete(directory, recursive: true);
    }
});

await CheckAsync("Private activity history accepts only supported windows", async () =>
{
    string directory = Directory.CreateTempSubdirectory("relay-activity-http-").FullName;
    try
    {
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        ActivityHistory history = new(directory, now);
        history.Record(now, 17);
        await using var app = Relay.Program.Create([], new CpuSeries(), history);
        await app.StartAsync();
        var feature = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        using HttpClient client = new() { BaseAddress = new Uri(feature.Addresses.Single()) };
        using var denied = await client.GetAsync("/api/metrics/players?hours=720");
        Require(denied.StatusCode == HttpStatusCode.Unauthorized, "Activity history must require a token.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('a', 64));
        using var invalid = await client.GetAsync("/api/metrics/players?hours=2");
        Require(invalid.StatusCode == HttpStatusCode.BadRequest, "Unsupported windows must be rejected.");
        using JsonDocument body = JsonDocument.Parse(await client.GetStringAsync("/api/metrics/players?hours=720"));
        Require(body.RootElement.GetProperty("samples")[0].GetProperty("value").GetDouble() == 17,
            "An authenticated history read must show the live aggregate.");
    }
    finally
    {
        Directory.Delete(directory, recursive: true);
    }
});

Check("Alert fires once for a sustained strict threshold and rearms after recovery", () =>
{
    var gate = new SustainedThreshold();
    Require(!gate.Observe(start, 5, true, 5, 60, 30), "Equality does not start an above breach.");
    Require(!gate.Observe(start.AddSeconds(30), 6, true, 5, 60, 30), "A single observation cannot fire.");
    Require(!gate.Observe(start.AddSeconds(60), null, true, 5, 60, 30), "Missing data interrupts the breach.");
    Require(!gate.Observe(start.AddSeconds(90), 7, true, 5, 60, 30), "Start a new consecutive interval.");
    Require(!gate.Observe(start.AddSeconds(120), 8, true, 5, 60, 30), "The interval is still short.");
    Require(gate.Observe(start.AddSeconds(150), 7, true, 5, 60, 30), "Fire after one minute of qualifying observations.");
    Require(!gate.Observe(start.AddSeconds(150), 8, true, 5, 60, 30), "Repeated samples never fire twice.");
    Require(!gate.Observe(start.AddSeconds(180), null, true, 5, 60, 30) && gate.Fired, "A gap is not recovery.");
    Require(!gate.Observe(start.AddSeconds(210), 5, true, 5, 60, 30) && !gate.Fired, "Recovery rearms the rule.");
    Require(!gate.Observe(start.AddSeconds(240), 7, true, 5, 60, 30), "Rearming starts a fresh interval.");
    Require(!gate.Observe(start.AddSeconds(300), 7, true, 5, 60, 30), "A missed cadence interrupts a qualifying interval.");
});

await CheckAsync("Alert endpoints enforce bearer access and retain acknowledgement across restart", async () =>
{
    string directory = Directory.CreateTempSubdirectory("relay-alerts-http-").FullName;
    try
    {
        string file = Path.Combine(directory, "alerts.json");
        CpuSeries series = new();
        await using var app = Relay.Program.Create([$"--Relay:AlertFile={file}", "--Relay:UiOrigin=http://localhost:7099"], series);
        await app.StartAsync();
        var feature = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        using HttpClient client = new() { BaseAddress = new Uri(feature.Addresses.Single()) };
        using var denied = await client.GetAsync("/api/alerts");
        Require(denied.StatusCode == HttpStatusCode.Unauthorized, "Alerts require bearer access.");
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/alerts/rules");
        preflight.Headers.Add("Origin", "http://localhost:7099");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");
        using var cors = await client.SendAsync(preflight);
        Require(cors.Headers.TryGetValues("Access-Control-Allow-Origin", out var allowed) &&
            allowed.Single() == "http://localhost:7099", "Only the configured workspace can use a separate forwarded origin.");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new string('a', 64));
        using var invalid = await client.PostAsJsonAsync("/api/alerts/rules",
            new AlertRule(Guid.Empty, "db-query", "above", 0, 1));
        Require(invalid.StatusCode == HttpStatusCode.BadRequest, "Sample metrics cannot create live alert rules.");
        using var created = await client.PostAsJsonAsync("/api/alerts/rules",
            new AlertRule(Guid.Empty, "cpu", "above", 50, 1));
        Require(created.IsSuccessStatusCode, "The live rule can be saved.");
        var alerts = app.Services.GetRequiredService<AlertStore>();
        DateTimeOffset now = TimeProvider.System.GetUtcNow();
        for (int index = 0; index <= 5; index++)
        {
            DateTimeOffset at = now.AddSeconds((index - 5) * 15);
            series.Record(at, $"cpu  {100 + index * 75} 0 0 {500 + index * 25} 0 0 0 0");
            alerts.Evaluate(at);
        }
        Require(alerts.Read().Events.Length == 1, "Consecutive live CPU observations create one event.");
        AlertEvent breach = alerts.Read().Events.Single();
        using var acknowledged = await client.PostAsync($"/api/alerts/events/{breach.Id}/acknowledge", null);
        Require(acknowledged.IsSuccessStatusCode, "The event can be acknowledged.");
        var reopened = new AlertStore(file, app.Services.GetRequiredService<MetricCatalog>());
        Require(reopened.Read().Events.Single().Acknowledged && reopened.Read().Rules.Single().Fired,
            "Acknowledgement persists without rearming the threshold.");
        reopened.Evaluate(now);
        Require(reopened.Read().Events.Length == 1, "Restart does not duplicate a latched breach.");
    }
    finally
    {
        Directory.Delete(directory, recursive: true);
    }
});

/// <summary>Reports a passing synchronous case or identifies the failing case.</summary>
static void Check(string name, Action run) => CheckAsync(name, () => { run(); return Task.CompletedTask; }).GetAwaiter().GetResult();

/// <summary>Reports a passing asynchronous case or identifies the failing case.</summary>
static async Task CheckAsync(string name, Func<Task> run)
{
    try
    {
        await run();
        Console.WriteLine($"PASS {name}");
    }
    catch (InvalidOperationException failure)
    {
        Console.Error.WriteLine($"FAIL {name}: {failure.Message}");
        Environment.ExitCode = 1;
    }
}

/// <summary>Fails a check with a description when its assertion is false.</summary>
static void Require(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}
