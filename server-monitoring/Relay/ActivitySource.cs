using System.Diagnostics;
using System.Globalization;

namespace Relay;

/// <summary>Reads one aggregate through the existing PostgreSQL client and an operator-provided libpq service.</summary>
public sealed class ActivitySource(string service)
{
    /// <summary>Counts distinct non-dev, non-deleted actors once across all game API instances.</summary>
    private const string _query = """
        SELECT count(DISTINCT e.player_id)
        FROM player_events e
        JOIN players p ON p.id = e.player_id
        WHERE e.event_type LIKE 'command.%'
          AND e.created_at > to_timestamp(:minute) - interval '5 minutes'
          AND e.created_at <= to_timestamp(:minute)
          AND p.dev_name IS NULL
          AND p.deleted_at IS NULL
        """;

    /// <summary>Runs a bounded read-only count. Null means the database could not supply a reading.</summary>
    public async Task<long?> CountAsync(DateTimeOffset minute, CancellationToken stoppingToken)
    {
        using CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        ProcessStartInfo start = new("psql")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true
        };
        start.Environment["PGSERVICE"] = service;
        start.Environment["PGCONNECT_TIMEOUT"] = "2";
        start.Environment["PGOPTIONS"] = "-c default_transaction_read_only=on -c statement_timeout=2000 -c lock_timeout=500";
        foreach (string argument in new[] { "-X", "-w", "-A", "-t", "-q", "-v", "ON_ERROR_STOP=1",
            "-v", FormattableString.Invariant($"minute={minute.ToUnixTimeSeconds()}") })
        {
            start.ArgumentList.Add(argument);
        }

        using Process process = Process.Start(start)!;
        try
        {
            // psql substitutes the numeric minute when reading SQL on stdin.
            await process.StandardInput.WriteLineAsync((_query + ";").AsMemory(), deadline.Token);
            process.StandardInput.Close();
            Task<string> output = process.StandardOutput.ReadToEndAsync(deadline.Token);
            Task errors = process.StandardError.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            await process.WaitForExitAsync(deadline.Token);
            await errors;
            string result = await output;
            return process.ExitCode == 0 &&
                long.TryParse(result.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out long count) ? count : null;
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill();
                await process.WaitForExitAsync(CancellationToken.None);
            }
        }
    }
}
