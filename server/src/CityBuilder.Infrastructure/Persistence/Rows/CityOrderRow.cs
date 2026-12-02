namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>
/// A row of <c>city_orders</c> (core-instructions/06-data-model.md, M1-05): one slot of the order board, holding an order or empty until its
/// refill second, or the caravan in town (slot −1). Its goods are <see cref="CityOrderGoodRow"/> rows.
/// </summary>
public sealed class CityOrderRow
{
    /// <summary><c>city_id</c>: the city (<see cref="CityRow"/>); with <see cref="Slot"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>slot</c>: the board slot, 0 or more, or −1 for the caravan.</summary>
    public short Slot { get; set; }

    /// <summary><c>order_number</c>: the order's number, 1 or more; null for an empty slot.</summary>
    public long? OrderNumber { get; set; }

    /// <summary><c>merchant_id</c>: the content id of the merchant who asks; null for an empty slot.</summary>
    public string? MerchantId { get; set; }

    /// <summary><c>price</c>: the coins the order pays, 0 or more; null for an empty slot.</summary>
    public long? Price { get; set; }

    /// <summary><c>created_at</c>: the city second the order appeared; null for an empty slot.</summary>
    public long? CreatedAt { get; set; }

    /// <summary><c>decoration_id</c>: the decoration the caravan brings, or null (only the caravan brings one).</summary>
    public string? DecorationId { get; set; }

    /// <summary><c>refill_at</c>: the city second an empty slot gets its next order; null for a held order.</summary>
    public long? RefillAt { get; set; }
}
