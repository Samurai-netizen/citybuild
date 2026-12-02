namespace CityBuilder.Api.Contracts;

/// <summary>A decoration of <see cref="ContentResponse"/>, as the content file writes it (M1-04): a Chronicle reward the city can own and place.</summary>
/// <param name="Id">The decoration's id, JSON <c>id</c>.</param>
/// <param name="Name">Its name for players, JSON <c>name</c>.</param>
public sealed record ContentDecoration(string Id, string Name);
