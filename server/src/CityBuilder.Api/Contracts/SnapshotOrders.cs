namespace CityBuilder.Api.Contracts;

/// <summary>
/// The <c>orders</c> object of a <see cref="SnapshotCity"/> (core-instructions/05-api-contract.md, M1-05; <c>04</c> section 21): the order
/// board and the caravan. The order seed and the clock origin are the server's and never shown, so a client can't foresee orders.
/// </summary>
/// <param name="Open">Whether the board has opened (the first Trading Post was finished), JSON <c>open</c>.</param>
/// <param name="Slots">The slots in slot order, JSON <c>slots</c>; empty while closed.</param>
/// <param name="Caravan">The caravan in town, JSON <c>caravan</c>; <c>null</c> for none.</param>
/// <param name="NextCaravanAt">The city second the next caravan arrives, JSON <c>nextCaravanAt</c>; <c>null</c> while closed.</param>
/// <param name="CaravansArrived">How many caravans have arrived, JSON <c>caravansArrived</c>.</param>
public sealed record SnapshotOrders(
    bool Open, IReadOnlyList<SnapshotOrderSlot> Slots, SnapshotOrder? Caravan, long? NextCaravanAt, long CaravansArrived);
