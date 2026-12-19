#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Audio;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Audio
{
    /// <summary>
    /// EditMode tests for <see cref="ProductionAudioEmitter"/>: camera zoom gating, proximity volume attenuation,
    /// and full-volume playback when a building's inspector menu is open.
    /// </summary>
    public sealed class ProductionAudioEmitterTests
    {
        /// <summary>Ambient building sounds stay silent when the camera is zoomed out beyond the max hearing distance.</summary>
        [Test]
        public void ZoomedOut_DoesNotPlayBuildingSounds()
        {
            GameContent content = CityTestData.Content();
            CityState city = CityWithWorkingWoodcutter(x: 5, y: 5);
            var played = new List<(string Id, float Volume)>();
            var config = new AudioConfig
            {
                ProductionSoundRadiusTiles = 4.5f,
                ProductionSoundMinCameraDistance = 3f,
                ProductionSoundMaxCameraDistance = 10f,
                ProductionSoundCooldownSeconds = 2f,
            };
            var emitter = new ProductionAudioEmitter(config, (id, vol) => played.Add((id, vol)));

            emitter.Tick(city, content, focusX: 5f, focusZ: 5f, cameraDistance: 15f, nowSeconds: 10.0, inspectedBuildingId: null);

            Assert.That(played, Is.Empty);
        }

        /// <summary>Zooming in near a working building plays its sound with volume scaled by proximity.</summary>
        [Test]
        public void ZoomedIn_PlaysWithProximityVolume_LouderWhenCloser()
        {
            GameContent content = CityTestData.Content();
            CityState city = CityWithWorkingWoodcutter(x: 5, y: 5);
            var played = new List<(string Id, float Volume)>();
            var config = new AudioConfig
            {
                ProductionSoundRadiusTiles = 4.5f,
                ProductionSoundMinCameraDistance = 3f,
                ProductionSoundMaxCameraDistance = 10f,
                ProductionSoundCooldownSeconds = 1f,
            };
            var emitter = new ProductionAudioEmitter(config, (id, vol) => played.Add((id, vol)));

            emitter.Tick(city, content, focusX: 7f, focusZ: 5f, cameraDistance: 7f, nowSeconds: 10.0, inspectedBuildingId: null);
            emitter.Tick(city, content, focusX: 5f, focusZ: 5f, cameraDistance: 3f, nowSeconds: 12.0, inspectedBuildingId: null);

            Assert.That(played.Count, Is.EqualTo(2));
            Assert.That(played[0].Id, Is.EqualTo("sfx_axe_chop"));
            Assert.That(played[1].Id, Is.EqualTo("sfx_axe_chop"));
            Assert.That(played[0].Volume, Is.GreaterThan(0f).And.LessThan(played[1].Volume));
            Assert.That(played[1].Volume, Is.EqualTo(1f).Within(0.01f));
        }

        /// <summary>Opening a working building's menu plays its sound at full volume regardless of camera distance.</summary>
        [Test]
        public void InspectedBuilding_PlaysFullVolumeRegardlessOfDistance()
        {
            GameContent content = CityTestData.Content();
            CityState city = CityWithWorkingWoodcutter(x: 5, y: 5);
            var played = new List<(string Id, float Volume)>();
            var config = new AudioConfig
            {
                ProductionSoundRadiusTiles = 4.5f,
                ProductionSoundMinCameraDistance = 3f,
                ProductionSoundMaxCameraDistance = 10f,
                ProductionSoundCooldownSeconds = 2f,
            };
            var emitter = new ProductionAudioEmitter(config, (id, vol) => played.Add((id, vol)));

            emitter.Tick(city, content, focusX: 0f, focusZ: 0f, cameraDistance: 30f, nowSeconds: 10.0, inspectedBuildingId: 1);

            Assert.That(played.Count, Is.EqualTo(1));
            Assert.That(played[0].Id, Is.EqualTo("sfx_axe_chop"));
            Assert.That(played[0].Volume, Is.EqualTo(1f).Within(0.001f));
        }

        /// <summary>Opening a working building's menu triggers its sound immediately even if a previous sound played recently.</summary>
        [Test]
        public void InspectedBuilding_OpeningMenuPlaysImmediatelyWithinCooldown()
        {
            GameContent content = CityTestData.Content();
            CityState city = CityWithWorkingWoodcutter(x: 5, y: 5);
            var played = new List<(string Id, float Volume)>();
            var config = new AudioConfig
            {
                ProductionSoundRadiusTiles = 4.5f,
                ProductionSoundMinCameraDistance = 3f,
                ProductionSoundMaxCameraDistance = 10f,
                ProductionSoundCooldownSeconds = 5f,
            };
            var emitter = new ProductionAudioEmitter(config, (id, vol) => played.Add((id, vol)));

            emitter.Tick(city, content, focusX: 5f, focusZ: 5f, cameraDistance: 3f, nowSeconds: 10.0, inspectedBuildingId: null);
            emitter.Tick(city, content, focusX: 0f, focusZ: 0f, cameraDistance: 30f, nowSeconds: 10.5, inspectedBuildingId: 1);

            Assert.That(played.Count, Is.EqualTo(2));
            Assert.That(played[1].Volume, Is.EqualTo(1f).Within(0.001f));
        }

        /// <summary>Builds a city containing one working woodcutter (id 1) at (<paramref name="x"/>, <paramref name="y"/>).</summary>
        private static CityState CityWithWorkingWoodcutter(int x, int y)
        {
            var buildings = new List<Building>
            {
                new Building(
                    1,
                    new BuildingTypeId("woodcutter"),
                    x,
                    y,
                    1,
                    1,
                    BuildingPhase.Producing,
                    100,
                    200,
                    0,
                    100,
                    100,
                    100,
                    new List<KeyValuePair<ItemId, long>>(),
                    new List<KeyValuePair<ItemId, long>>()),
            };
            return new CityState(
                clock: 100,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: buildings,
                completedResearch: new List<ResearchId>(),
                activeResearch: null);
        }
    }
}
