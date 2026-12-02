namespace CityBuilder.Simulation.Tests;

/// <summary>The scaling by a permille that rounds down (M1-05: an order's price, <c>04</c> section 21), and the remainder that is never negative.</summary>
public sealed class ApplyPermilleTests
{
    /// <summary>The value times the permille, divided by 1 000, rounded down.</summary>
    [Theory]
    [InlineData(0L, 1500, 0L)]
    [InlineData(100L, 1000, 100L)]
    [InlineData(99L, 1450, 143L)]
    [InlineData(7L, 1999, 13L)]
    [InlineData(250L, 2000, 500L)]
    public void ApplyPermille_ValueAndFactor_RoundsDown(long value, int permille, long expected)
    {
        Assert.Equal(expected, IntegerMath.ApplyPermille(value, permille));
    }

    /// <summary>A negative value or permille is refused, the value named first.</summary>
    [Theory]
    [InlineData(-1L, 1000, "value")]
    [InlineData(1L, -1, "permille")]
    [InlineData(-1L, -1, "value")]
    public void ApplyPermille_Negative_Throws(long value, int permille, string name)
    {
        Assert.Equal(name, Assert.Throws<ArgumentOutOfRangeException>(() => IntegerMath.ApplyPermille(value, permille)).ParamName);
    }

    /// <summary>A product past <c>long</c> overflows instead of wrapping.</summary>
    [Fact]
    public void ApplyPermille_ProductTooLarge_Throws()
    {
        Assert.Throws<OverflowException>(() => IntegerMath.ApplyPermille(long.MaxValue / 2, 3000));
    }

    /// <summary>The remainder is from 0 to the divisor − 1, also for a negative value.</summary>
    [Theory]
    [InlineData(0L, 7L, 0L)]
    [InlineData(10L, 7L, 3L)]
    [InlineData(-1L, 7L, 6L)]
    [InlineData(-14L, 7L, 0L)]
    [InlineData(-3_600L, 86_400L, 82_800L)]
    [InlineData(long.MinValue, 86_400L, 30_592L)]
    public void FloorMod_Value_RemainderFromZero(long value, long divisor, long expected)
    {
        Assert.Equal(expected, IntegerMath.FloorMod(value, divisor));
    }

    /// <summary>A divisor of 0 or below is refused.</summary>
    [Theory]
    [InlineData(0L)]
    [InlineData(-5L)]
    public void FloorMod_DivisorNotPositive_Throws(long divisor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IntegerMath.FloorMod(10, divisor));
    }
}
