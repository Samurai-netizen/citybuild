using System.Globalization;

namespace CityBuilder.Application.Cities;

/// <summary>
/// The seed of a city's merchant orders (M1-05, decision 1; <c>04</c> section 21): the engine has no city id, so the server derives one
/// number from it, the same for every request and in the migration of the cities stored before M1-05.
/// </summary>
public static class OrderSeed
{
    /// <summary>
    /// The seed of the city <paramref name="cityId"/>: the last 16 hex digits of the id's text, read as the bits of a signed 64-bit number
    /// (the <c>AddMerchantOrders</c> migration computes the same in SQL).
    /// </summary>
    /// <param name="cityId">The city's id.</param>
    /// <returns>The seed.</returns>
    public static long Of(Guid cityId) =>
        unchecked((long)ulong.Parse(cityId.ToString("N").AsSpan(16), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
}
