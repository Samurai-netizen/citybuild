namespace CityBuilder.Simulation.Tests;

/// <summary>The identity of a decoration: the shared equality and ordering contract of content ids.</summary>
public sealed class DecorationIdTests : ContentIdOrderContract<DecorationId>
{
    /// <inheritdoc/>
    protected override DecorationId Create(string text) => new(text);

    /// <inheritdoc/>
    protected override string ValueOf(DecorationId id) => id.Value;

    /// <inheritdoc/>
    protected override bool EqualsOperator(DecorationId left, DecorationId right) => left == right;

    /// <inheritdoc/>
    protected override bool NotEqualsOperator(DecorationId left, DecorationId right) => left != right;

    /// <inheritdoc/>
    protected override bool LessThanOperator(DecorationId left, DecorationId right) => left < right;

    /// <inheritdoc/>
    protected override bool LessThanOrEqualOperator(DecorationId left, DecorationId right) => left <= right;

    /// <inheritdoc/>
    protected override bool GreaterThanOperator(DecorationId left, DecorationId right) => left > right;

    /// <inheritdoc/>
    protected override bool GreaterThanOrEqualOperator(DecorationId left, DecorationId right) => left >= right;
}
