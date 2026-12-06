namespace CityBuilder.Api.Contracts;

/// <summary>A tier of <see cref="ContentOrders"/> (M1-05, <c>04</c> section 21): the board's orders from a chapter on.</summary>
/// <param name="FromChapter">The first chapter the tier applies to, JSON <c>fromChapter</c>.</param>
/// <param name="Merchants">The merchants who may ask, in the tier's order, JSON <c>merchants</c>.</param>
/// <param name="Kinds">How many kinds one order mixes, JSON <c>kinds</c>.</param>
/// <param name="Amounts">Each good's amount range, JSON <c>amounts</c>: item id to range, by item id.</param>
/// <param name="MarkupPermille">The price band over the reference prices, in permille, JSON <c>markupPermille</c>.</param>
/// <param name="RefillSeconds">How long an emptied slot waits for its next order, JSON <c>refillSeconds</c>.</param>
public sealed record ContentOrderTier(
    int FromChapter,
    IReadOnlyList<string> Merchants,
    ContentRange Kinds,
    IReadOnlyDictionary<string, ContentRange> Amounts,
    ContentRange MarkupPermille,
    long RefillSeconds);
