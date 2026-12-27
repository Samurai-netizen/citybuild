namespace CityBuilder.Api.Contracts;

/// <summary>
/// The merchant orders, the <c>orders</c> object of <see cref="ContentResponse"/> (core-instructions/05-api-contract.md, M1-05; <c>04</c>
/// section 21), in the content file's form so the client's factory rebuilds them: the order building, the board's slots, the caravan's day,
/// the reference prices, the merchants, the tiers and the caravan.
/// </summary>
/// <param name="Building">The order building's type id, JSON <c>building</c>.</param>
/// <param name="Slots">The board's slots, JSON <c>slots</c>.</param>
/// <param name="DaySeconds">The caravan's day in seconds, JSON <c>daySeconds</c>.</param>
/// <param name="DayStartSecond">The second of the UTC day a caravan arrives, JSON <c>dayStartSecond</c>.</param>
/// <param name="ShapeBudget">The generator's shape budget, JSON <c>shapeBudget</c>.</param>
/// <param name="SmallOrderSharePermille">The board's target share of all-small cards, in permille.</param>
/// <param name="StorageReserve">Units of effective storage reserved per good on new cards, JSON <c>storageReserve</c>.</param>
/// <param name="Prices">The reference prices, JSON <c>prices</c>: item id to coins, by item id.</param>
/// <param name="Merchants">The merchants, JSON <c>merchants</c>, in the content's order.</param>
/// <param name="Mixer">The merchant of orders that mix kinds, JSON <c>mixer</c>.</param>
/// <param name="Tiers">The tiers by first chapter, JSON <c>tiers</c>.</param>
/// <param name="Caravan">The caravan, JSON <c>caravan</c>.</param>
public sealed record ContentOrders(
    string Building,
    int Slots,
    long DaySeconds,
    long DayStartSecond,
    long ShapeBudget,
    int SmallOrderSharePermille,
    long StorageReserve,
    IReadOnlyDictionary<string, long> Prices,
    IReadOnlyList<ContentMerchant> Merchants,
    string Mixer,
    IReadOnlyList<ContentOrderTier> Tiers,
    ContentCaravan Caravan);
