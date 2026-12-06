namespace CityBuilder.Api.Contracts;

/// <summary>The daily caravan of <see cref="ContentOrders"/> (M1-05, <c>04</c> section 21).</summary>
/// <param name="Merchant">The merchant who brings it, JSON <c>merchant</c>.</param>
/// <param name="Kinds">How many kinds it mixes, JSON <c>kinds</c>.</param>
/// <param name="AmountFactor">What it multiplies the open tier's amounts by, JSON <c>amountFactor</c>.</param>
/// <param name="MarkupPermille">Its price over the reference prices, in permille, JSON <c>markupPermille</c>.</param>
/// <param name="DecorationEvery">Every how many caravans one brings a decoration, JSON <c>decorationEvery</c>.</param>
/// <param name="Decorations">The decorations they bring in turn, JSON <c>decorations</c>.</param>
public sealed record ContentCaravan(
    string Merchant, ContentRange Kinds, long AmountFactor, int MarkupPermille, int DecorationEvery, IReadOnlyList<string> Decorations);
