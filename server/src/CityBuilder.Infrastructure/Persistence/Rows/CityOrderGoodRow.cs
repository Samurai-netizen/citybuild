namespace CityBuilder.Infrastructure.Persistence.Rows;

/// <summary>A row of <c>city_order_goods</c> (core-instructions/06-data-model.md, M1-05): how much of one good an order asks.</summary>
public sealed class CityOrderGoodRow
{
    /// <summary><c>city_id</c>: the city; with <see cref="Slot"/> the order (<see cref="CityOrderRow"/>), and with <see cref="ItemId"/> the primary key.</summary>
    public Guid CityId { get; set; }

    /// <summary><c>slot</c>: the order's slot, −1 for the caravan.</summary>
    public short Slot { get; set; }

    /// <summary><c>item_id</c>: the good's content id.</summary>
    public string ItemId { get; set; } = string.Empty;

    /// <summary><c>quantity</c>: how much the order asks, 1 or more.</summary>
    public long Quantity { get; set; }
}
