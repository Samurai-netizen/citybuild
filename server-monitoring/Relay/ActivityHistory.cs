namespace Relay;

/// <summary>Retains minute-level game activity aggregates.</summary>
public sealed class ActivityHistory
{
    /// <summary>Opens the aggregate history directory.</summary>
    public ActivityHistory(string directory, DateTimeOffset now) { }

    /// <summary>Records a minute observation.</summary>
    public void Record(DateTimeOffset at, long? count) { }

    /// <summary>Returns the requested view of history.</summary>
    public MetricSample[] Read(ActivityMetric metric, DateTimeOffset now, int hours) => [];
}
