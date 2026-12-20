namespace CityBuilder.Api.Auth;

/// <summary>
/// Account lifecycle settings (M1-12 Part B), configuration section <c>Account</c>: deletion grace period before permanent purge.
/// </summary>
public sealed class AccountOptions
{
    /// <summary>The configuration section's name.</summary>
    public const string SectionName = "Account";

    /// <summary>Minimum allowed <see cref="DeletionGraceDays"/>.</summary>
    public const int MinDeletionGraceDays = 1;

    /// <summary>Maximum allowed <see cref="DeletionGraceDays"/>.</summary>
    public const int MaxDeletionGraceDays = 365;

    /// <summary>
    /// <c>Account:DeletionGraceDays</c>: days between a deletion request and permanent purge of personal rows and the town.
    /// Default 30 days; between <see cref="MinDeletionGraceDays"/> and <see cref="MaxDeletionGraceDays"/>, or the start stops.
    /// </summary>
    public int DeletionGraceDays { get; set; } = 30;
}
