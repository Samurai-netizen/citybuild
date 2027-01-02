using System.Text.Json;
using CityBuilder.Simulation.State;

namespace CityBuilder.Infrastructure.Persistence.Mapping;

/// <summary>Round-trips survey progress within the city row.</summary>
internal static class SurveyMapping
{
    /// <summary>The JSON shape uses camel case for compatibility with the data migration.</summary>
    private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>A serialized tile coordinate.</summary>
    /// <param name="X">Column.</param>
    /// <param name="Y">Row.</param>
    private sealed record Tile(int X, int Y);

    /// <summary>Data written to the city row.</summary>
    /// <param name="Discovered">The permanent discoveries.</param>
    /// <param name="Queue">The queue, in the player's order.</param>
    /// <param name="WorkDone">Worker-seconds completed on the first tile.</param>
    /// <param name="WorkFraction">Fractional worker-second done on the first tile, zero in older saves.</param>
    private sealed record Data(Tile[] Discovered, Tile[] Queue, int WorkDone, int WorkFraction);

    /// <summary>Encodes survey state, using null for a city with no surveys.</summary>
    public static string? Write(SurveyState state) => state.Discovered.Count == 0 && state.Queue.Count == 0
        ? null
        : JsonSerializer.Serialize(new Data(
            state.Discovered.Select(tile => new Tile(tile.X, tile.Y)).ToArray(),
            state.Queue.Select(tile => new Tile(tile.X, tile.Y)).ToArray(),
            state.WorkDone, state.WorkFraction), _json);

    /// <summary>Restores survey state. A null value starts the city with no discoveries.</summary>
    public static SurveyState? Read(string? value)
    {
        if (value is null)
        {
            return null;
        }

        Data data = JsonSerializer.Deserialize<Data>(value, _json) ?? throw new ArgumentException("Expected a survey object.", nameof(value));
        return new SurveyState(data.Discovered.Select(tile => new SurveyTile(tile.X, tile.Y)),
            data.Queue.Select(tile => new SurveyTile(tile.X, tile.Y)), data.WorkDone, data.WorkFraction);
    }
}
