namespace CityBuilder.Domain.Operations;

/// <summary>
/// A bounded client-side error report stored for alpha diagnostics (M1-13 part C, <c>core-instructions/12-decisions.md</c> G35 / 059).
/// Intentionally carries zero personal data: no player id, IP address, device identifier, token, or display name.
/// </summary>
/// <param name="ClientVersion">Client build version string, at most <see cref="MaxClientVersionLength"/> characters.</param>
/// <param name="Platform">Client OS / platform tag (e.g. <c>Android 13</c>), at most <see cref="MaxPlatformLength"/> characters.</param>
/// <param name="ErrorType">Exception or error category name, at most <see cref="MaxErrorTypeLength"/> characters.</param>
/// <param name="Message">Short diagnostic message without personal data, at most <see cref="MaxMessageLength"/> characters.</param>
/// <param name="StackTrace">Optional truncated stack trace, at most <see cref="MaxStackTraceLength"/> characters.</param>
/// <param name="Context">Optional screen or subsystem tag, at most <see cref="MaxContextLength"/> characters.</param>
/// <param name="ReceivedAt">Server UTC timestamp when the report was accepted.</param>
public sealed record ClientErrorReport(
    string ClientVersion,
    string Platform,
    string ErrorType,
    string Message,
    string? StackTrace,
    string? Context,
    DateTimeOffset ReceivedAt)
{
    /// <summary>Maximum allowed length of <see cref="ClientVersion"/>.</summary>
    public const int MaxClientVersionLength = 32;

    /// <summary>Maximum allowed length of <see cref="Platform"/>.</summary>
    public const int MaxPlatformLength = 32;

    /// <summary>Maximum allowed length of <see cref="ErrorType"/>.</summary>
    public const int MaxErrorTypeLength = 128;

    /// <summary>Maximum allowed length of <see cref="Message"/>.</summary>
    public const int MaxMessageLength = 512;

    /// <summary>Maximum allowed length of <see cref="StackTrace"/>.</summary>
    public const int MaxStackTraceLength = 2048;

    /// <summary>Maximum allowed length of <see cref="Context"/>.</summary>
    public const int MaxContextLength = 256;
}
