using System.Text.Json.Serialization;

namespace Relay;

/// <summary>A supported widget size in grid cells.</summary>
public sealed record MetricSize(int Width, int Height);

/// <summary>Versioned metadata for discovering and displaying a metric.</summary>
public sealed record MetricDefinition(string Id, int Version, string Name, string Unit, string Description,
    string Source, string Mode, int SampleSeconds, IReadOnlyList<string> AllowedAggregations,
    string DefaultChart, IReadOnlyList<MetricSize> SupportedSizes,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int[]? HistoryHours = null);

/// <summary>One observed or missing metric value.</summary>
public sealed record MetricSample(DateTimeOffset At, double? Value);

/// <summary>A metric's current data state and ordered window of observations.</summary>
public sealed record MetricSeries(string State, MetricSample[] Samples,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? StepSeconds = null);

/// <summary>Connects a definition to an independent series reader.</summary>
public sealed record MetricModule(MetricDefinition Definition, Func<DateTimeOffset, MetricSample[]> ReadSamples,
    Func<DateTimeOffset, int, MetricSample[]>? ReadHistory = null)
{
    /// <summary>Reads the metric and derives its current state from the observations and cadence.</summary>
    public MetricSeries Read(DateTimeOffset now, int hours)
    {
        MetricSample[] samples = ReadHistory?.Invoke(now, hours) ?? ReadSamples(now);
        string state = samples.Length == 0 ? "missing"
            : now - samples[^1].At > TimeSpan.FromSeconds(2 * Definition.SampleSeconds) ? "stale"
            : samples[^1].Value is null ? "unavailable"
            : "available";
        return new MetricSeries(state, samples, ReadHistory is null ? null : ActivityHistory.StepSeconds(hours));
    }
}

/// <summary>Indexes the registered modules by their stable IDs.</summary>
public sealed class MetricCatalog(IEnumerable<MetricModule> modules)
{
    /// <summary>Registered modules keyed by ID. Duplicate IDs fail at startup.</summary>
    private readonly Dictionary<string, MetricModule> _modules =
        modules.ToDictionary(module => module.Definition.Id, StringComparer.Ordinal);

    /// <summary>Lists metadata in stable ID order.</summary>
    public MetricDefinition[] Definitions() =>
        [.. _modules.Values.Select(module => module.Definition).OrderBy(definition => definition.Id, StringComparer.Ordinal)];

    /// <summary>Reads one metric, returning null when no module is registered for the ID.</summary>
    public MetricSeries? Read(string id, DateTimeOffset now, int hours) =>
        _modules.TryGetValue(id, out MetricModule? module) ? module.Read(now, hours) : null;
}
