namespace Relay;

/// <summary>Recognizes sustained breaches over consecutive observations.</summary>
public sealed class SustainedThreshold
{
    /// <summary>Timestamp of the latest observation processed for this rule.</summary>
    private DateTimeOffset? _last;

    /// <summary>Start of the consecutive qualifying interval.</summary>
    private DateTimeOffset? _since;

    /// <summary>True after this breach has already emitted an event.</summary>
    public bool Fired { get; set; }

    /// <summary>Copies evaluation state so persistence can succeed before adopting a transition.</summary>
    public SustainedThreshold Copy() => (SustainedThreshold)MemberwiseClone();

    /// <summary>Interrupts the qualifying interval without treating missing data as recovery.</summary>
    public void BreakInterval() => _since = null;

    /// <summary>Applies an observation and reports one event per sustained strict threshold breach.</summary>
    public bool Observe(DateTimeOffset at, double? value, bool above, double threshold, int durationSeconds, int cadence)
    {
        if (_last is DateTimeOffset last)
        {
            if (at <= last)
            {
                return false;
            }

            if ((at - last).TotalSeconds > cadence * 1.5)
            {
                _since = null;
            }
        }

        _last = at;
        if (value is null)
        {
            _since = null;
            return false;
        }

        bool qualifying = above ? value > threshold : value < threshold;
        if (!qualifying)
        {
            Fired = false;
            _since = null;
            return false;
        }

        _since ??= at;
        if (Fired || (at - _since.Value).TotalSeconds < durationSeconds)
        {
            return false;
        }

        Fired = true;
        return true;
    }
}
