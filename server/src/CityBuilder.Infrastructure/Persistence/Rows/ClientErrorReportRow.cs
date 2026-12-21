namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// EF Core persistence row for <c>client_error_reports</c> (M1-13 part C, <c>core-instructions/06-data-model.md</c>).
/// Intentionally has no player or device identifier columns so client diagnostics remain free of personal data.
/// </summary>
public sealed class ClientErrorReportRow
{
    /// <summary>Surrogate identity primary key assigned by PostgreSQL.</summary>
    public long Id { get; set; }

    /// <summary>Client build version string.</summary>
    public string ClientVersion { get; set; } = string.Empty;

    /// <summary>Client platform / OS tag.</summary>
    public string Platform { get; set; } = string.Empty;

    /// <summary>Exception or error category name.</summary>
    public string ErrorType { get; set; } = string.Empty;

    /// <summary>Bounded diagnostic message without personal data.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Optional bounded stack trace.</summary>
    public string? StackTrace { get; set; }

    /// <summary>Optional screen or subsystem context tag.</summary>
    public string? Context { get; set; }

    /// <summary>Server UTC timestamp when the report was accepted.</summary>
    public DateTimeOffset ReceivedAt { get; set; }
}
