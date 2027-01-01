namespace Relay;

/// <summary>A sustained breach and its independent operator acknowledgement.</summary>
/// <param name="Id">Stable server-assigned event ID.</param>
/// <param name="RuleId">Rule that emitted the event.</param>
/// <param name="MetricId">ID of the metric that breached its threshold.</param>
/// <param name="At">Timestamp of the qualifying observation.</param>
/// <param name="Value">Observed value in the metric's native units.</param>
/// <param name="Acknowledged">Whether an operator marked the event read.</param>
public sealed record AlertEvent(Guid Id, Guid RuleId, string MetricId, DateTimeOffset At, double Value, bool Acknowledged = false);
