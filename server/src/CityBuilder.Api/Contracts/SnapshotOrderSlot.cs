namespace CityBuilder.Api.Contracts;

/// <summary>A slot of the order board in a <see cref="SnapshotOrders"/> (M1-05): an order, or empty until its refill second.</summary>
/// <param name="Slot">The slot, from 0, JSON <c>slot</c>.</param>
/// <param name="Order">The order it holds, JSON <c>order</c>; <c>null</c> while empty.</param>
/// <param name="RefillAt">The city second an empty slot gets its next order, JSON <c>refillAt</c>; <c>null</c> while it holds one.</param>
public sealed record SnapshotOrderSlot(int Slot, SnapshotOrder? Order, long? RefillAt);
