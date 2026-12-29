using System.Globalization;

namespace Relay;

/// <summary>One timestamped CPU interval, with a missing reading represented by null.</summary>
public sealed record CpuSample(DateTimeOffset At, double? BusyPercent);

/// <summary>Calculates and retains recent host CPU intervals.</summary>
public sealed class CpuSeries
{
    /// <summary>The collector and client polling cadence in seconds.</summary>
    public const int SampleSeconds = 15;

    /// <summary>The maximum number of intervals retained in one hour.</summary>
    private const int _capacity = 3600 / SampleSeconds;

    /// <summary>Guards the sample queue and its current baseline.</summary>
    private readonly object _gate = new();

    /// <summary>Recent samples in the order in which they were recorded.</summary>
    private readonly Queue<CpuSample> _samples = new(_capacity);

    /// <summary>The prior counters and when they were observed.</summary>
    private (DateTimeOffset At, long[] Counters)? _previous;

    /// <summary>Records the next aggregate Linux CPU counter row or a missing read.</summary>
    public void Record(DateTimeOffset at, string? row)
    {
        long[]? counters = Parse(row);
        lock (_gate)
        {
            double? busy = null;
            if (counters is not null && _previous is { } previous &&
                at > previous.At && at - previous.At <= TimeSpan.FromSeconds(2 * SampleSeconds))
            {
                busy = BusyPercent(previous.Counters, counters);
            }

            _previous = counters is null ? null : (at, counters);
            if (_samples.Count == _capacity)
            {
                _samples.Dequeue();
            }

            _samples.Enqueue(new CpuSample(at, busy));
        }
    }

    /// <summary>Returns samples within the trailing hour in timestamp order.</summary>
    public CpuSample[] Read(DateTimeOffset now)
    {
        lock (_gate)
        {
            DateTimeOffset cutoff = now.AddHours(-1);
            return [.. _samples.Where(sample => sample.At > cutoff && sample.At <= now).OrderBy(sample => sample.At)];
        }
    }

    /// <summary>Parses the eight non-overlapping aggregate CPU counters in Linux's proc stat row.</summary>
    private static long[]? Parse(string? row)
    {
        string[]? fields = row?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields is not { Length: >= 9 } || fields[0] != "cpu")
        {
            return null;
        }

        long[] counters = new long[8];
        for (int i = 0; i < counters.Length; i++)
        {
            if (!long.TryParse(fields[i + 1], NumberStyles.None, CultureInfo.InvariantCulture, out counters[i]))
            {
                return null;
            }
        }

        return counters;
    }

    /// <summary>Calculates the busy share from monotonic counters, treating idle and I/O wait as idle.</summary>
    private static double? BusyPercent(long[] previous, long[] current)
    {
        double total = 0;
        double busy = 0;
        for (int i = 0; i < current.Length; i++)
        {
            long delta = current[i] - previous[i];
            if (delta < 0)
            {
                return null;
            }

            total += delta;
            if (i is not (3 or 4))
            {
                busy += delta;
            }
        }

        return total > 0 ? 100 * busy / total : null;
    }
}
