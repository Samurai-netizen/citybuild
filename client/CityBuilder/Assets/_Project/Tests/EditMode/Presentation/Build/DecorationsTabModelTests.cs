#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Build
{
    /// <summary>
    /// The decorations tab of the build menu (M1-06): one entry per decoration the city has, owned (still to place) against placed, in content
    /// order; an entry with none left to place can't be picked; a tab with none says where decorations come from; a placed decoration's tile
    /// gives the put-away intent.
    /// </summary>
    public sealed class DecorationsTabModelTests
    {
        /// <summary>The well's id.</summary>
        private static readonly DecorationId Well = new DecorationId("well");

        /// <summary>The bench's id.</summary>
        private static readonly DecorationId Bench = new DecorationId("bench");

        /// <summary>A city owning <paramref name="owned"/> and with <paramref name="placed"/> on the map.</summary>
        private static CityState City(IEnumerable<KeyValuePair<DecorationId, long>> owned, IEnumerable<PlacedDecoration> placed)
        {
            return new CityState(0, 1, 1, 500, Array.Empty<Building>(), Array.Empty<ResearchId>(), null, ownedDecorations: owned, placedDecorations: placed);
        }

        /// <summary>
        /// Two wells to place and one placed, one bench placed and none left: both listed in content order (bench before well) with their
        /// counts; only the well can be picked.
        /// </summary>
        [Test]
        public void Create_ListsOwnedAgainstPlaced()
        {
            CityState city = City(
                new[] { new KeyValuePair<DecorationId, long>(Well, 2) },
                new[] { new PlacedDecoration(Well, 1, 1), new PlacedDecoration(Bench, 2, 1) });

            DecorationsTabModel tab = DecorationsTabModel.Create(BuildMenuTestData.Content(), city);

            Assert.That(tab.Entries.Count, Is.EqualTo(2));
            DecorationEntryModel bench = tab.Entries[0];
            DecorationEntryModel well = tab.Entries[1];
            Assert.That((bench.Id, bench.Name, bench.ToPlace, bench.Placed, bench.CanPlace), Is.EqualTo((Bench, "Bench", 0L, 1, false)));
            Assert.That((well.Id, well.Name, well.ToPlace, well.Placed, well.CanPlace), Is.EqualTo((Well, "Well", 2L, 1, true)));
            Assert.That(well.CountText, Is.EqualTo("2 to place · 1 placed"));
            Assert.That(bench.CountText, Is.EqualTo("All placed · 1 placed"));
            Assert.That(tab.EmptyText, Is.Empty);
        }

        /// <summary>A city with no decorations gets an empty tab that says where they come from.</summary>
        [Test]
        public void Create_WithNone_SaysWhereTheyComeFrom()
        {
            DecorationsTabModel tab = DecorationsTabModel.Create(BuildMenuTestData.Content(), City(Array.Empty<KeyValuePair<DecorationId, long>>(), Array.Empty<PlacedDecoration>()));

            Assert.That(tab.Entries, Is.Empty);
            Assert.That(tab.EmptyText, Is.EqualTo("No decorations yet: Chronicle goals and caravans give them."));
        }

        /// <summary>A tile with a decoration names it and gives the put-away intent; a bare tile gives none.</summary>
        [Test]
        public void PutAway_OnADecorationsTile_GivesTheIntent()
        {
            CityState city = City(Array.Empty<KeyValuePair<DecorationId, long>>(), new[] { new PlacedDecoration(Well, 3, 4) });

            Assert.That(DecorationsTabModel.TryPutAway(BuildMenuTestData.Content(), city, new GridCoordinate(3, 4), out string name, out CommandIntent? intent), Is.True);
            Assert.That((name, intent), Is.EqualTo(("Well", CommandIntent.PutAwayDecoration(3, 4))));
            Assert.That(DecorationsTabModel.TryPutAway(BuildMenuTestData.Content(), city, new GridCoordinate(0, 0), out _, out CommandIntent? none), Is.False);
            Assert.That(none, Is.Null);
        }
    }
}
