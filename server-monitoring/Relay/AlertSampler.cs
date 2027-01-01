namespace Relay;

/// <summary>Evaluates in-app thresholds independently of the browser and game traffic.</summary>
public sealed class AlertSampler(AlertStore alerts, TimeProvider clock, ILogger<AlertSampler> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(TimeSpan.FromSeconds(5), clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                alerts.Evaluate(clock.GetUtcNow());
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("Relay could not persist alert transitions.");
            }
        }
    }
}
