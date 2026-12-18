#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Build
{
    /// <summary>
    /// The decorations tab of the build menu (M1-06, <c>29</c> → Decorations): one entry per decoration the city owns or has placed, in content
    /// order, owned (still to place) against placed. Picking an entry starts the placement flow's decoration mode; a placed decoration's tile
    /// gives the put-away intent (<see cref="TryPutAway"/>). Immutable; make one per city.
    /// </summary>
    public sealed class DecorationsTabModel
    {
        /// <summary>What an empty tab says.</summary>
        public const string NoneText = "No decorations yet: Chronicle goals and caravans give them.";

        /// <summary>Creates the tab from its entries.</summary>
        private DecorationsTabModel(IReadOnlyList<DecorationEntryModel> entries)
        {
            Entries = entries;
        }

        /// <summary>The entries, in content order.</summary>
        public IReadOnlyList<DecorationEntryModel> Entries { get; }

        /// <summary>Where decorations come from, while the city has none; empty otherwise.</summary>
        public string EmptyText => Entries.Count == 0 ? NoneText : string.Empty;

        /// <summary>The tab for <paramref name="city"/>.</summary>
        /// <param name="content">The content that names the decorations.</param>
        /// <param name="city">The displayed city.</param>
        /// <returns>The tab.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static DecorationsTabModel Create(GameContent content, CityState city)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            var entries = new List<DecorationEntryModel>();
            foreach (DecorationDefinition decoration in content.Decorations)
            {
                city.OwnedDecorations.TryGetValue(decoration.Id, out long toPlace);
                int placed = 0;
                foreach (PlacedDecoration standing in city.PlacedDecorations)
                {
                    placed += standing.Id == decoration.Id ? 1 : 0;
                }

                if (toPlace > 0 || placed > 0)
                {
                    entries.Add(new DecorationEntryModel(decoration.Id, decoration.Name, toPlace, placed));
                }
            }

            return new DecorationsTabModel(entries);
        }

        /// <summary>The put-away of the decoration on <paramref name="tile"/>, if one stands there.</summary>
        /// <param name="content">The content that names the decoration.</param>
        /// <param name="city">The displayed city.</param>
        /// <param name="tile">The tile the player selected.</param>
        /// <param name="name">The decoration's name, or empty.</param>
        /// <param name="intent">The put-away intent, or null.</param>
        /// <returns>True when a decoration stands there.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> or <paramref name="city"/> is null.</exception>
        public static bool TryPutAway(GameContent content, CityState city, GridCoordinate tile, out string name, out CommandIntent? intent)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (!city.TryGetDecorationAt(tile.X, tile.Y, out PlacedDecoration? placed))
            {
                name = string.Empty;
                intent = null;
                return false;
            }

            name = content.TryGetDecoration(placed.Id, out DecorationDefinition? definition) ? definition.Name : placed.Id.Value;
            intent = CommandIntent.PutAwayDecoration(tile.X, tile.Y);
            return true;
        }
    }
}
