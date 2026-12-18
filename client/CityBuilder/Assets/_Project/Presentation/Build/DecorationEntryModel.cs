#nullable enable

using System.Globalization;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Build
{
    /// <summary>One entry of the decorations tab (M1-06): a decoration the city has, how many are still to place and how many stand on the map. Immutable.</summary>
    public sealed class DecorationEntryModel
    {
        /// <summary>Creates an entry.</summary>
        /// <param name="id">The decoration's id.</param>
        /// <param name="name">Its display name from the content.</param>
        /// <param name="toPlace">How many the city owns and has not placed.</param>
        /// <param name="placed">How many stand on the map.</param>
        public DecorationEntryModel(DecorationId id, string name, long toPlace, int placed)
        {
            Id = id;
            Name = name;
            ToPlace = toPlace;
            Placed = placed;
        }

        /// <summary>The decoration's id.</summary>
        public DecorationId Id { get; }

        /// <summary>Its display name.</summary>
        public string Name { get; }

        /// <summary>How many the city owns and has not placed.</summary>
        public long ToPlace { get; }

        /// <summary>How many stand on the map.</summary>
        public int Placed { get; }

        /// <summary>Whether one can be placed: the city owns one not placed yet.</summary>
        public bool CanPlace => ToPlace > 0;

        /// <summary>The counts line, for example <c>2 to place · 1 placed</c>, or <c>All placed · 1 placed</c>.</summary>
        public string CountText => Loc.Format(
            "deco.count_line",
            ToPlace > 0 ? Loc.Format("deco.to_place", ToPlace.ToString(CultureInfo.InvariantCulture)) : Loc.Get("deco.all_placed"),
            Placed.ToString(CultureInfo.InvariantCulture));
    }
}
