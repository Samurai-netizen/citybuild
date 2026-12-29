namespace Relay;

/// <summary>Views over the minute-by-minute active player counts.</summary>
public enum ActivityMetric
{
    /// <summary>Distinct active players at the sample minute.</summary>
    Players,
    /// <summary>Maximum observed active players over a trailing 24 hours.</summary>
    RollingPeak,
    /// <summary>Maximum observed active players since UTC midnight.</summary>
    UtcPeak
}
