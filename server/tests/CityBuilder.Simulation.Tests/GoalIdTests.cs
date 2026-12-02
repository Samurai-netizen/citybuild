namespace CityBuilder.Simulation.Tests;

/// <summary>The identity of a Chronicle goal: the shared equality and ordering contract of content ids.</summary>
public sealed class GoalIdTests : ContentIdOrderContract<GoalId>
{
    /// <inheritdoc/>
    protected override GoalId Create(string text) => new(text);

    /// <inheritdoc/>
    protected override string ValueOf(GoalId id) => id.Value;

    /// <inheritdoc/>
    protected override bool EqualsOperator(GoalId left, GoalId right) => left == right;

    /// <inheritdoc/>
    protected override bool NotEqualsOperator(GoalId left, GoalId right) => left != right;

    /// <inheritdoc/>
    protected override bool LessThanOperator(GoalId left, GoalId right) => left < right;

    /// <inheritdoc/>
    protected override bool LessThanOrEqualOperator(GoalId left, GoalId right) => left <= right;

    /// <inheritdoc/>
    protected override bool GreaterThanOperator(GoalId left, GoalId right) => left > right;

    /// <inheritdoc/>
    protected override bool GreaterThanOrEqualOperator(GoalId left, GoalId right) => left >= right;
}
