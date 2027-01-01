namespace Relay;

/// <summary>Reads aggregate CPU counters on the host without accessing the game service.</summary>
internal sealed class CpuSampler(CpuSeries series, TimeProvider clock) : BackgroundService
{
    /// <summary>Captures a baseline immediately, then samples on the 15-second cadence.</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(CpuSeries.SampleSeconds), clock);
        do
        {
            string? row = ReadCpu();
            series.Record(clock.GetUtcNow(), row);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>Reads only the first line of proc stat, returning a gap on unsupported hosts or failed reads.</summary>
    private static string? ReadCpu()
    {
        if (!OperatingSystem.IsLinux())
        {
            return null;
        }

        try
        {
            using StreamReader reader = File.OpenText("/proc/stat");
            return reader.ReadLine();
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
