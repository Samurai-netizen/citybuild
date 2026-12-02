namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>city_goals</c> (core-instructions/06-data-model.md, M1-04): one completed Chronicle goal of a city, claimed or not
/// (core-instructions/04-simulation-model.md, section 20). A goal not completed yet has no row.
/// </summary>
public sealed class CityGoalRow
{
    /// <summary><c>city_id</c>: the city (<see cref="CityRow"/>); with <see cref="GoalId"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>goal_id</c>: the goal's content id.</summary>
    public string GoalId { get; set; } = string.Empty;

    /// <summary><c>completed_at</c>: the city clock second the goal completed, 0 or more.</summary>
    public long CompletedAt { get; set; }

    /// <summary><c>claimed_at</c>: the city clock second its reward was claimed, not before <see cref="CompletedAt"/>; null until then.</summary>
    public long? ClaimedAt { get; set; }
}
