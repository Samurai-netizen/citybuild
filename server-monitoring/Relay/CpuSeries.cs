namespace Relay;

/// <summary>One timestamped CPU interval, with a missing reading represented by null.</summary>
public sealed record CpuSample(DateTimeOffset At, double? BusyPercent);

/// <summary>Calculates and retains recent host CPU intervals.</summary>
public sealed class CpuSeries
{
    /// <summary>Records the next aggregate Linux CPU counter row or a missing read.</summary>
    public void Record(DateTimeOffset at, string? row) { }

    /// <summary>Returns recent samples in time order.</summary>
    public CpuSample[] Read(DateTimeOffset now) => [];
}
