using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/account/delete</c> (M1-12 Part B): explicit confirmation flag. Unknown JSON properties are refused (400).
/// </summary>
/// <param name="Confirm">Must be <see langword="true"/> to request deletion.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record DeleteAccountRequest(bool? Confirm);
