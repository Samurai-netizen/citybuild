namespace Relay;

/// <summary>The bounded rules and recent events persisted by one Relay installation.</summary>
/// <param name="Rules">Configured rules and their breach state.</param>
/// <param name="Events">Recent in-app breach events.</param>
public sealed record AlertSnapshot(AlertRule[] Rules, AlertEvent[] Events);
