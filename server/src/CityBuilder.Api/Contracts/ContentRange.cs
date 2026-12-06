namespace CityBuilder.Api.Contracts;

/// <summary>A range of whole numbers in <see cref="ContentOrders"/> (M1-05), as the content file writes it: both ends included.</summary>
/// <param name="Min">The smallest value, JSON <c>min</c>.</param>
/// <param name="Max">The largest value, JSON <c>max</c>.</param>
public sealed record ContentRange(long Min, long Max);
