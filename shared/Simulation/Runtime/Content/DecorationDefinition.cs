#nullable enable
using System;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// One decoration (<c>core-instructions/29-era1-chronicle.md</c> → Decorations): something a goal gives the city to own. Placing it is
    /// M1-06's, which adds its tile and the shop's price.
    /// </summary>
    public sealed class DecorationDefinition
    {
        /// <summary>Creates a decoration from values the shape phase has read.</summary>
        internal DecorationDefinition(DecorationId id, string name)
        {
            Id = id;
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        /// <summary>The decoration's id.</summary>
        public DecorationId Id { get; }

        /// <summary>The display name, for example <c>Well</c>.</summary>
        public string Name { get; }
    }
}
