namespace Relay;

/// <summary>Adapts the existing host CPU series to the metric catalog.</summary>
internal static class CpuMetric
{
    /// <summary>Registers CPU metadata and its live reader.</summary>
    public static MetricModule Create(IServiceProvider services)
    {
        CpuSeries series = services.GetRequiredService<CpuSeries>();
        return new MetricModule(
            new MetricDefinition("cpu", 1, "CPU", "%", "Busy share of aggregate host CPU time.",
                "Linux /proc/stat", "live", CpuSeries.SampleSeconds, ["latest"], "line", [new(1, 1), new(2, 1), new(2, 2)]),
            now => [.. series.Read(now).Select(sample => new MetricSample(sample.At, sample.BusyPercent))]);
    }
}
