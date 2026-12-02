namespace CityBuilder.Simulation.Tests;

/// <summary>The identity of a merchant: the shared equality and ordering contract of content ids.</summary>
public sealed class MerchantIdTests : ContentIdOrderContract<MerchantId>
{
    /// <inheritdoc/>
    protected override MerchantId Create(string text) => new(text);

    /// <inheritdoc/>
    protected override string ValueOf(MerchantId id) => id.Value;

    /// <inheritdoc/>
    protected override bool EqualsOperator(MerchantId left, MerchantId right) => left == right;

    /// <inheritdoc/>
    protected override bool NotEqualsOperator(MerchantId left, MerchantId right) => left != right;

    /// <inheritdoc/>
    protected override bool LessThanOperator(MerchantId left, MerchantId right) => left < right;

    /// <inheritdoc/>
    protected override bool LessThanOrEqualOperator(MerchantId left, MerchantId right) => left <= right;

    /// <inheritdoc/>
    protected override bool GreaterThanOperator(MerchantId left, MerchantId right) => left > right;

    /// <inheritdoc/>
    protected override bool GreaterThanOrEqualOperator(MerchantId left, MerchantId right) => left >= right;
}
