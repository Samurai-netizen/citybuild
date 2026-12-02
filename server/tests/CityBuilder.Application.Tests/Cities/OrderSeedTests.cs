using CityBuilder.Application.Cities;

namespace CityBuilder.Application.Tests.Cities;

/// <summary>
/// <see cref="OrderSeed.Of"/> (M1-05, decision 1): a city's order seed is the last 16 hex digits of its id's text as a signed 64-bit number,
/// the same rule the <c>AddMerchantOrders</c> migration applies in SQL to the cities stored before it.
/// </summary>
public sealed class OrderSeedTests
{
    /// <summary>The last 16 hex digits, read as the bits of a signed number: a leading 8 gives a negative seed.</summary>
    /// <param name="id">The city id.</param>
    /// <param name="expected">The seed.</param>
    [Theory]
    [InlineData("c17e0000-0000-4000-8000-0000000000a5", unchecked((long)0x80000000000000A5UL))]
    [InlineData("00000000-0000-0000-0000-000000000000", 0L)]
    [InlineData("ffffffff-ffff-ffff-7fff-ffffffffffff", long.MaxValue)]
    [InlineData("01937a2b-5c00-7d4e-9f10-123456789abc", unchecked((long)0x9F10123456789ABCUL))]
    public void Of_CityId_IsItsLastSixteenHexDigits(string id, long expected) =>
        Assert.Equal(expected, OrderSeed.Of(new Guid(id)));
}
