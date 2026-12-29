using System.Globalization;

namespace Relay;

/// <summary>Retains only aggregate minute counts, with UTC daily partitions for expiry.</summary>
public sealed class ActivityHistory
{
    /// <summary>History retention in complete and partially observed UTC days.</summary>
    private const int _retentionDays = 35;

    /// <summary>Minute slots in one UTC day and the trailing peak window.</summary>
    private const int _minutesPerDay = 1440;

    /// <summary>Directory exclusive to this Relay instance's aggregate files.</summary>
    private readonly string _directory;

    /// <summary>Stored minute counts, including failed reads represented as null.</summary>
    private readonly SortedDictionary<long, long?> _counts = [];

    /// <summary>Synchronizes writes and snapshots while readers calculate history independently.</summary>
    private readonly Lock _gate = new();

    /// <summary>Last UTC day on which retention was enforced.</summary>
    private long _prunedDay = long.MinValue;

    /// <summary>Opens the retained daily files and removes expired partitions.</summary>
    public ActivityHistory(string directory, DateTimeOffset now)
    {
        _directory = Directory.CreateDirectory(directory).FullName;
        long day = Minute(now) / _minutesPerDay;
        Prune(day);
        foreach (string file in Directory.EnumerateFiles(_directory, "activity-v1-*.log"))
        {
            if (FileDay(file) is not long fileDay || fileDay > day)
            {
                continue;
            }

            foreach (string line in File.ReadLines(file))
            {
                string[] fields = line.Split(',');
                if (fields is not [string slot, string value, "."] ||
                    !long.TryParse(slot, NumberStyles.None, CultureInfo.InvariantCulture, out long minute) ||
                    minute / _minutesPerDay != fileDay)
                {
                    continue;
                }

                if (value.Length == 0)
                {
                    _counts.TryAdd(minute, null);
                }
                else if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long count))
                {
                    _counts.TryAdd(minute, count);
                }
            }
        }
    }

    /// <summary>Appends one observation per UTC minute. A missing read must not be recorded as zero.</summary>
    public void Record(DateTimeOffset at, long? count)
    {
        long minute = Minute(at);
        lock (_gate)
        {
            long day = minute / _minutesPerDay;
            if (day > _prunedDay)
            {
                Prune(day);
            }

            if (day < _prunedDay - _retentionDays || _counts.ContainsKey(minute))
            {
                return;
            }

            // The leading newline separates a previous torn write. A completed record ends in a marker.
            string file = Path.Combine(_directory, FormattableString.Invariant($"activity-v1-{day}.log"));
            File.AppendAllText(file, FormattableString.Invariant($"\n{minute},{count},.\n"));
            _counts.Add(minute, count);
        }
    }

    /// <summary>Returns peak-per-bucket history and the exact latest observation for the selected range.</summary>
    public MetricSample[] Read(ActivityMetric metric, DateTimeOffset now, int hours)
    {
        long end = Minute(now);
        long from = end - hours * 60L + 1;
        Dictionary<long, long?> counts;
        lock (_gate)
        {
            counts = _counts.Where(entry => entry.Key >= from - _minutesPerDay + 1 && entry.Key <= end)
                .ToDictionary();
        }

        if (counts.Count == 0 || counts.Keys.Max() < from)
        {
            return [];
        }

        long last = counts.Keys.Max();
        int width = StepSeconds(hours) / 60;
        var peaks = new LinkedList<(long Minute, long Count)>();
        List<MetricSample> samples = [];
        long? bucket = null;
        long? daily = null;
        for (long minute = counts.Keys.Min(); minute <= last; minute++)
        {
            if (minute % _minutesPerDay == 0)
            {
                daily = null;
            }

            while (peaks.First is { } first && first.Value.Minute <= minute - _minutesPerDay)
            {
                peaks.RemoveFirst();
            }

            long? current = counts.GetValueOrDefault(minute);
            if (current is long count)
            {
                daily = Max(daily, count);
                while (peaks.Last is { } tail && tail.Value.Count <= count)
                {
                    peaks.RemoveLast();
                }

                peaks.AddLast((minute, count));
            }

            if (minute < from)
            {
                continue;
            }

            long? value = current is null ? null : metric switch
            {
                ActivityMetric.RollingPeak => peaks.First?.Value.Count,
                ActivityMetric.UtcPeak => daily,
                _ => current
            };
            if (minute == last)
            {
                if (width > 1 && (minute - from) % width != 0 && minute > counts.Keys.Min())
                {
                    samples.Add(Observation(minute - 1, bucket));
                }

                samples.Add(Observation(minute, value));
            }
            else
            {
                bucket = Max(bucket, value);
                if ((minute - from + 1) % width == 0)
                {
                    samples.Add(Observation(minute, bucket));
                    bucket = null;
                }
            }
        }

        return [.. samples];
    }

    /// <summary>Returns the sampling bucket size in seconds for each supported range.</summary>
    public static int StepSeconds(int hours) => hours switch { 1 => 60, 24 => 300, 720 => 3600, _ => 60 };

    /// <summary>Deletes partitions older than the retained window and releases their in-memory counts.</summary>
    private void Prune(long day)
    {
        long cutoff = day - _retentionDays;
        foreach (string file in Directory.EnumerateFiles(_directory, "activity-v1-*.log"))
        {
            if (FileDay(file) is long partition && partition < cutoff)
            {
                File.Delete(file);
            }
        }

        foreach (long minute in _counts.Keys.TakeWhile(minute => minute < cutoff * _minutesPerDay).ToArray())
        {
            _counts.Remove(minute);
        }

        _prunedDay = day;
    }

    /// <summary>Extracts a UTC day only from this collector's versioned filenames.</summary>
    private static long? FileDay(string file) =>
        long.TryParse(Path.GetFileNameWithoutExtension(file).AsSpan("activity-v1-".Length),
            NumberStyles.None, CultureInfo.InvariantCulture, out long day) ? day : null;

    /// <summary>Converts timestamps to integer UTC minutes from the Unix epoch.</summary>
    private static long Minute(DateTimeOffset at) => at.ToUnixTimeSeconds() / 60;

    /// <summary>Builds a timestamped value from a stored minute slot.</summary>
    private static MetricSample Observation(long minute, long? value) =>
        new(DateTimeOffset.FromUnixTimeSeconds(minute * 60), value);

    /// <summary>Returns the largest known observation, ignoring missing readings.</summary>
    private static long? Max(long? first, long? second) =>
        first is long left && second is long right ? Math.Max(left, right) : first ?? second;
}
