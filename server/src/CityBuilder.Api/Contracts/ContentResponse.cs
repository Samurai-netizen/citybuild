namespace CityBuilder.Api.Contracts;

/// <summary>
/// The answer of <c>GET /api/v1/content</c> (core-instructions/05-api-contract.md): the game content the server runs on, the same for every
/// player until the server restarts with new content. The client fetches it once and again when a snapshot's <c>contentVersion</c> differs.
/// Every list is in a fixed order (eras by number, everything else by id in ordinal order), so the text is the same on every call.
/// </summary>
/// <param name="ContentVersion">The content's version, JSON <c>contentVersion</c>, for example <c>mvp-1</c>.</param>
/// <param name="Rules">The rules that apply to every city, JSON <c>rules</c>.</param>
/// <param name="StartingCity">What a new city starts with, JSON <c>startingCity</c>.</param>
/// <param name="Eras">The eras, JSON <c>eras</c>, by ascending number.</param>
/// <param name="Items">The items, JSON <c>items</c>, by id.</param>
/// <param name="Buildings">The building types, JSON <c>buildings</c>, by id.</param>
/// <param name="Research">The research nodes, JSON <c>research</c>, by id.</param>
/// <param name="Roads">The road levels, JSON <c>roads</c>, by ascending level.</param>
/// <param name="AmountPresets">The amount presets a trip or a route may always use, JSON <c>amountPresets</c>, by id (CR-0008).</param>
/// <param name="Map">The map every city stands on, JSON <c>map</c>; <see langword="null"/> for content without one, where every tile is grass
/// and open (M1-03).</param>
/// <param name="Bridge">The bridge, JSON <c>bridge</c>; <see langword="null"/> for content without one (M1-03).</param>
/// <param name="Decorations">The decorations, JSON <c>decorations</c>, by id; empty for content without a Chronicle (M1-04).</param>
/// <param name="Chapters">The Chronicle's chapters, JSON <c>chapters</c>, by number; empty for content without one (M1-04).</param>
/// <param name="Orders">The merchant orders and the caravan, JSON <c>orders</c> (M1-05); <c>null</c> for content without them.</param>
/// <param name="TownName">The town-name rules, JSON <c>townName</c> (M1-06); <c>null</c> for content where no town can be named.</param>
public sealed record ContentResponse(
    string ContentVersion,
    ContentRules Rules,
    ContentStartingCity StartingCity,
    IReadOnlyList<ContentEra> Eras,
    IReadOnlyList<ContentItem> Items,
    IReadOnlyList<ContentBuilding> Buildings,
    IReadOnlyList<ContentResearch> Research,
    IReadOnlyList<ContentRoadLevel> Roads,
    IReadOnlyList<ContentAmountPreset> AmountPresets,
    ContentMap? Map,
    ContentBridge? Bridge,
    IReadOnlyList<ContentDecoration> Decorations,
    IReadOnlyList<ContentChapter> Chapters,
    ContentOrders? Orders,
    ContentTownName? TownName);
