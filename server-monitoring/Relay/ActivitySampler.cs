using System.ComponentModel;

namespace Relay;

/// <summary>Samples the shared activity aggregate without putting monitoring work on game request paths.</summary>
public sealed class ActivitySampler(ActivityHistory history, ActivitySource source, TimeProvider clock,
    ILogger<ActivitySampler> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            DateTimeOffset now = clock.GetUtcNow();
            DateTimeOffset minute = DateTimeOffset.FromUnixTimeSeconds(now.ToUnixTimeSeconds() / 60 * 60);
            long? count = null;
            try
            {
                count = await source.CountAsync(minute, stoppingToken);
            }
            catch (Exception exception) when (exception is IOException or Win32Exception)
            {
                // Keep connection diagnostics out of the service log.
                logger.LogWarning("Relay could not start or read the PostgreSQL activity query.");
            }

            try
            {
                history.Record(minute, count);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Relay could not store the activity observation.");
            }

            TimeSpan delay = minute.AddMinutes(1) - clock.GetUtcNow();
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, clock, stoppingToken);
            }
        }
    }
}
