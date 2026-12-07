namespace CityBuilder.Api.Contracts;

/// <summary>A merchant order or the caravan in a <see cref="SnapshotOrders"/> (M1-05): what it asks and pays.</summary>
/// <param name="Number">The order's number, JSON <c>number</c>: <c>fulfil-order</c> and <c>dismiss-order</c> name it.</param>
/// <param name="MerchantId">The merchant who asks, JSON <c>merchantId</c>.</param>
/// <param name="Goods">The goods and amounts, JSON <c>goods</c>: item id to quantity, by item id.</param>
/// <param name="Price">The coins it pays, JSON <c>price</c>.</param>
/// <param name="CreatedAt">The city second it appeared, JSON <c>createdAt</c>.</param>
/// <param name="DecorationId">The decoration a caravan brings, JSON <c>decorationId</c>; <c>null</c> for none (always for a board order).</param>
public sealed record SnapshotOrder(
    long Number, string MerchantId, IReadOnlyDictionary<string, long> Goods, long Price, long CreatedAt, string? DecorationId);
