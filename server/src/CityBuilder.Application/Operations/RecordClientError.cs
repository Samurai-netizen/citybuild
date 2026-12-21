using System.Text.RegularExpressions;
using CityBuilder.Domain.Operations;

namespace CityBuilder.Application.Operations;

/// <summary>
/// Validates and records bounded, personal-data-free client error reports (<c>POST /api/v1/client-errors</c>, M1-13 part C).
/// Refuses blank required fields, oversized strings, or payloads containing obvious secrets or personal data (Bearer tokens, JWTs, or
/// email addresses) before persisting with the server clock.
/// </summary>
/// <param name="repository">Persists accepted reports.</param>
/// <param name="clock">The server clock stamping <see cref="ClientErrorReport.ReceivedAt"/>.</param>
public sealed partial class RecordClientError(IClientErrorReportRepository repository, TimeProvider clock)
{
    /// <summary>Validates <paramref name="input"/> and persists it when valid.</summary>
    /// <param name="input">The client-submitted diagnostic fields.</param>
    /// <param name="cancellationToken">Cancels the database write.</param>
    /// <returns><see langword="null"/> on success, or a validation error message when refused.</returns>
    public async Task<string?> ExecuteAsync(ClientErrorInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        string? error = ValidateRequired("clientVersion", input.ClientVersion, ClientErrorReport.MaxClientVersionLength)
            ?? ValidateRequired("platform", input.Platform, ClientErrorReport.MaxPlatformLength)
            ?? ValidateRequired("errorType", input.ErrorType, ClientErrorReport.MaxErrorTypeLength)
            ?? ValidateRequired("message", input.Message, ClientErrorReport.MaxMessageLength)
            ?? ValidateOptional("stackTrace", input.StackTrace, ClientErrorReport.MaxStackTraceLength)
            ?? ValidateOptional("context", input.Context, ClientErrorReport.MaxContextLength);

        if (error is not null)
        {
            return error;
        }

        var report = new ClientErrorReport(
            input.ClientVersion!.Trim(),
            input.Platform!.Trim(),
            input.ErrorType!.Trim(),
            input.Message!.Trim(),
            string.IsNullOrWhiteSpace(input.StackTrace) ? null : input.StackTrace.Trim(),
            string.IsNullOrWhiteSpace(input.Context) ? null : input.Context.Trim(),
            clock.GetUtcNow());

        await repository.AddAsync(report, cancellationToken);
        return null;
    }

    /// <summary>Checks a required field for presence, length bound, and absence of sensitive markers.</summary>
    /// <param name="name">The JSON field name for error reporting.</param>
    /// <param name="value">The submitted string.</param>
    /// <param name="maxLength">The maximum allowed character length.</param>
    /// <returns>An error message, or <see langword="null"/> if valid.</returns>
    private static string? ValidateRequired(string name, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return $"{name} is required.";
        }

        return ValidateOptional(name, value, maxLength);
    }

    /// <summary>Checks an optional field for length bound and absence of control/PII/token markers.</summary>
    /// <param name="name">The JSON field name for error reporting.</param>
    /// <param name="value">The submitted string, or <see langword="null"/>.</param>
    /// <param name="maxLength">The maximum allowed character length.</param>
    /// <returns>An error message, or <see langword="null"/> if valid.</returns>
    private static string? ValidateOptional(string name, string? value, int maxLength)
    {
        if (value is null)
        {
            return null;
        }

        if (value.Length > maxLength)
        {
            return $"{name} must be at most {maxLength} characters.";
        }

        if (ContainsDisallowedControlChar(value))
        {
            return $"{name} contains disallowed control characters.";
        }

        if (ContainsPersonalDataOrSecret(value))
        {
            return $"{name} must not contain personal data or authentication tokens.";
        }

        return null;
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> contains a control character other than CR/LF/TAB.</summary>
    /// <param name="value">The text to inspect.</param>
    /// <returns><see langword="true"/> if an unsafe control character is present.</returns>
    private static bool ContainsDisallowedControlChar(string value)
    {
        foreach (char ch in value)
        {
            if (char.IsControl(ch) && ch is not ('\n' or '\r' or '\t'))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Returns <see langword="true"/> when <paramref name="value"/> contains Bearer tokens, JWTs, or email addresses.</summary>
    /// <param name="value">The text to inspect.</param>
    /// <returns><see langword="true"/> if a sensitive pattern matches.</returns>
    private static bool ContainsPersonalDataOrSecret(string value) =>
        value.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)
        || JwtPattern().IsMatch(value)
        || EmailPattern().IsMatch(value);

    /// <summary>Matches compact JWS/JWT payloads starting with a base64url JSON header (<c>eyJ...</c>).</summary>
    /// <returns>The compiled regular expression.</returns>
    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]*", RegexOptions.CultureInvariant)]
    private static partial Regex JwtPattern();

    /// <summary>Matches email addresses (<c>local@domain.tld</c>) to keep personal data out of error logs.</summary>
    /// <returns>The compiled regular expression.</returns>
    [GeneratedRegex(@"[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex EmailPattern();
}

/// <summary>Unvalidated input passed from the API contract to <see cref="RecordClientError"/>.</summary>
/// <param name="ClientVersion">Client version string.</param>
/// <param name="Platform">Client platform tag.</param>
/// <param name="ErrorType">Exception or error type name.</param>
/// <param name="Message">Short diagnostic message.</param>
/// <param name="StackTrace">Optional stack trace.</param>
/// <param name="Context">Optional screen or subsystem context.</param>
public sealed record ClientErrorInput(
    string? ClientVersion,
    string? Platform,
    string? ErrorType,
    string? Message,
    string? StackTrace,
    string? Context);
