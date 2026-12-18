namespace CityBuilder.Api.Contracts;

/// <summary>
/// The town-name rules of <see cref="ContentResponse"/>, as the content file writes them (M1-06): the client checks a name with the same
/// shared rules before it sends it.
/// </summary>
/// <param name="MinLength">The fewest characters of a name, JSON <c>minLength</c>.</param>
/// <param name="MaxLength">The most characters of a name, JSON <c>maxLength</c>.</param>
/// <param name="Deny">Words no name may contain, in any case, JSON <c>deny</c>, in the content's order.</param>
/// <param name="DefaultName">The name a town has until its player names it, JSON <c>defaultName</c>.</param>
public sealed record ContentTownName(int MinLength, int MaxLength, IReadOnlyList<string> Deny, string DefaultName);
