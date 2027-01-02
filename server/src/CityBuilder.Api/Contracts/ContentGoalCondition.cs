using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// A goal's condition as one flat object, as the content file writes it (M1-04, <c>core-instructions/29-era1-chronicle.md</c>): the kind and
/// the fields that kind uses; every other field is <see langword="null"/>. The kinds are <c>townNamed</c>, <c>buildingCount</c>
/// (<c>building</c> or any, <c>minLevel</c>, <c>count</c>), <c>produced</c> (<c>item</c>, <c>count</c>), <c>researchDone</c>
/// (<c>research</c>), <c>roadTiles</c> (<c>road</c>, <c>count</c>), <c>routesSet</c>, <c>ordersFulfilled</c> and
/// <c>caravansFulfilled</c> (<c>count</c>), and <c>everyTypeAtLevel</c> (<c>minLevel</c>).
/// </summary>
/// <param name="Kind">The kind, JSON <c>kind</c>.</param>
/// <param name="Building">The building type, JSON <c>building</c>; <see langword="null"/> for any type or a kind without one.</param>
/// <param name="MinLevel">The lowest level that counts, JSON <c>minLevel</c>.</param>
/// <param name="Count">How many, JSON <c>count</c>.</param>
/// <param name="Item">The item made, JSON <c>item</c>.</param>
/// <param name="Research">The research node, JSON <c>research</c>.</param>
/// <param name="Road">The tiles counted, JSON <c>road</c>: <c>road</c> (any land road) or <c>bridge</c>.</param>
/// <param name="Area">The survey area letter, present for tile discoveries.</param>
/// <param name="Scope">The starting point of a cumulative counter, included when it differs from the kind's default.</param>
public sealed record ContentGoalCondition(
    string Kind, string? Building, int? MinLevel, long? Count, string? Item, string? Research, string? Road,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Area = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Scope = null);
