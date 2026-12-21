namespace CityBuilder.Api.Persistence;

/// <summary>
/// Parses process startup mode flags such as explicit one-shot database migration (<c>--migrate</c>), so production deploys apply
/// migrations deliberately before starting the HTTP server (<c>core-instructions/06-data-model.md</c>).
/// </summary>
public static class StartupMode
{
    /// <summary>The command-line flag that applies pending database migrations and exits without listening for HTTP traffic.</summary>
    public const string MigrateFlag = "--migrate";

    /// <summary>Returns <see langword="true"/> when the process arguments request one-shot migration mode.</summary>
    /// <param name="args">The command-line arguments passed to the server process.</param>
    /// <returns><see langword="true"/> if <see cref="MigrateFlag"/> is present; otherwise <see langword="false"/>.</returns>
    public static bool IsMigrateOnly(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        foreach (string arg in args)
        {
            if (string.Equals(arg, MigrateFlag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
