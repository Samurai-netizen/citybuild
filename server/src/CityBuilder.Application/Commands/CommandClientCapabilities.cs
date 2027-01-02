namespace CityBuilder.Application.Commands;

/// <summary>The protocol capabilities advertised by the HTTP client for the current command.</summary>
/// <param name="SupportsFounding">Whether the client can use the founding city snapshot and commands.</param>
public sealed record CommandClientCapabilities(bool SupportsFounding);
