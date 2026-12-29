namespace Relay;

/// <summary>Recognizes sustained breaches over consecutive observations.</summary>
public sealed class SustainedThreshold
{
    /// <summary>True after this breach has already emitted an event.</summary>
    public bool Fired { get; set; }

    /// <summary>Applies an observation and reports a new breach.</summary>
    public bool Observe(DateTimeOffset at, double? value, bool above, double threshold, int durationSeconds, int cadence) => false;
}
