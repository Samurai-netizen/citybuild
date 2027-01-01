namespace Relay;

/// <summary>Provides illustrative database query durations before live telemetry is configured.</summary>
internal static class DbQueryMetric
{
    /// <summary>Interval in seconds between illustrative samples.</summary>
    private const int _sampleSeconds = 15;

    /// <summary>Registers query-time metadata and its isolated fixture reader.</summary>
    public static MetricModule Create() => new(
        new MetricDefinition("db-query", 1, "DB query", "ms", "Illustrative average database query time per interval.",
            "Built-in fixture", "sample", _sampleSeconds, ["latest"], "line", [new(1, 1), new(2, 1), new(2, 2)]),
        ReadFixture);

    /// <summary>Returns a deterministic sample pattern on the metric's interval boundaries.</summary>
    private static MetricSample[] ReadFixture(DateTimeOffset now)
    {
        long seconds = now.ToUnixTimeSeconds();
        DateTimeOffset end = DateTimeOffset.FromUnixTimeSeconds(seconds - seconds % _sampleSeconds);
        return [new(end.AddSeconds(-3 * _sampleSeconds), 21), new(end.AddSeconds(-2 * _sampleSeconds), null),
            new(end.AddSeconds(-_sampleSeconds), 33), new(end, 26)];
    }
}
