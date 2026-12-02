namespace CityBuilder.Application.Cities;

/// <summary>
/// The seed of a city's merchant orders (M1-05, decision 1; <c>04</c> section 21): the engine has no city id, so the server derives one
/// number from it, the same for every request and in the migration of the cities stored before M1-05.
/// </summary>
public static class OrderSeed
{
    /// <summary>The seed of the city <paramref name="cityId"/> (red stub).</summary>
    /// <param name="cityId">The city's id.</param>
    /// <returns>Not yet.</returns>
    public static long Of(Guid cityId) => throw new NotImplementedException();
}
