using CityBuilder.Application.Commands;
using Microsoft.Extensions.Primitives;

namespace CityBuilder.Api.Http;

/// <summary>Reads the command client's explicit support for the founding wire contract.</summary>
public static class FoundingRulesHeader
{
    /// <summary>The capability header used by clients that implement the founding protocol.</summary>
    public const string HeaderName = "X-City-Rules";

    /// <summary>The capability token for the founding V1 commands and snapshot extensions.</summary>
    public const string FoundingV1 = "founding-v1";

    /// <summary>Reads a single exact capability token without granting any authority over city rules.</summary>
    public static CommandClientCapabilities Read(HttpContext? context)
    {
        StringValues values = context?.Request.Headers[HeaderName] ?? StringValues.Empty;
        return new CommandClientCapabilities(values.Count == 1 && string.Equals(values[0], FoundingV1, StringComparison.Ordinal));
    }
}
