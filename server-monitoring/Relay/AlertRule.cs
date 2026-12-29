namespace Relay;

/// <summary>An installation-local strict threshold rule with its enabled and breach state.</summary>
/// <param name="Id">Stable server-assigned rule ID.</param>
/// <param name="MetricId">A registered live metric ID.</param>
/// <param name="Direction">Above or below the threshold, excluding equality.</param>
/// <param name="Threshold">Value in the metric's native units.</param>
/// <param name="DurationMinutes">Consecutive qualifying duration in minutes.</param>
/// <param name="Enabled">Whether the rule is evaluated.</param>
/// <param name="Fired">Whether the current breach already produced an event.</param>
public sealed record AlertRule(Guid Id, string MetricId, string Direction, double Threshold, int DurationMinutes,
    bool Enabled = true, bool Fired = false);
