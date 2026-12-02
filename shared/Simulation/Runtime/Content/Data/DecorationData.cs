#nullable enable

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// One decoration as the content file writes it (<c>core-instructions/29-era1-chronicle.md</c> → Decorations): its id and name. A goal can
    /// give one (M1-04); placing it, its tile and the shop's price are M1-06's.
    /// </summary>
    public sealed class DecorationData
    {
        /// <summary>The decoration's id, for example <c>well</c>.</summary>
        public string? Id { get; set; }

        /// <summary>The decoration's display name.</summary>
        public string? Name { get; set; }
    }
}
