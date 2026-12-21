namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/client-errors</c> (core-instructions/05-api-contract.md, M1-13 part C): bounded diagnostic fields with
/// no personal data.
/// </summary>
/// <param name="ClientVersion">Client build version string (required, at most 32 characters).</param>
/// <param name="Platform">Client OS or platform tag (required, at most 32 characters).</param>
/// <param name="ErrorType">Exception or error category name (required, at most 128 characters).</param>
/// <param name="Message">Short diagnostic message without personal data or tokens (required, at most 512 characters).</param>
/// <param name="StackTrace">Optional truncated stack trace (at most 2048 characters).</param>
/// <param name="Context">Optional screen or subsystem context tag (at most 256 characters).</param>
public sealed record ClientErrorRequest(
    string? ClientVersion,
    string? Platform,
    string? ErrorType,
    string? Message,
    string? StackTrace,
    string? Context);
