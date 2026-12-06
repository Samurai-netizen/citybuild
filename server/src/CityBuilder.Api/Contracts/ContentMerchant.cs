namespace CityBuilder.Api.Contracts;

/// <summary>A merchant of <see cref="ContentOrders"/> (M1-05): who asks for goods on the order board or brings the caravan.</summary>
/// <param name="Id">The merchant's content id, JSON <c>id</c>.</param>
/// <param name="Name">The display name, JSON <c>name</c>.</param>
/// <param name="Items">The goods the merchant asks for, its kind, JSON <c>items</c>; empty for the mixer and the caravan's merchant.</param>
public sealed record ContentMerchant(string Id, string Name, IReadOnlyList<string> Items);
