#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Audio;
using CityBuilder.Client.Tests.EditMode.Art;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Audio
{
    /// <summary>
    /// Scan and contract tests for <see cref="SoundMap"/> and <see cref="TimeOfDayClock"/> (M1-08 part A):
    /// every UI action, event kind, command kind, and Era I producer building maps to a valid <c>AR-M1-08</c> sound id,
    /// and the code stays symmetrically aligned with <c>docs/assets/requests/AR-M1-08.md</c> and <see cref="PendingAssets.Audio"/>.
    /// </summary>
    public sealed class SoundMapTests
    {
        /// <summary>Matches canonical audio row ids in <c>AR-M1-08.md</c>.</summary>
        private static readonly Regex ArAudioIdRegex = new Regex(
            @"^\|\s*`((?:music|amb|sfx)_[a-z0-9_]+)`\s*\|",
            RegexOptions.Multiline | RegexOptions.Compiled);

        /// <summary>Every <see cref="UiAudioAction"/> maps to a valid <c>sfx_*</c> id in <see cref="SoundMap.AllSoundIds"/>.</summary>
        [Test]
        public void EveryUiAction_MapsToValidSfxId()
        {
            var allIds = new HashSet<string>(SoundMap.AllSoundIds, StringComparer.Ordinal);
            foreach (UiAudioAction action in Enum.GetValues(typeof(UiAudioAction)))
            {
                string id = SoundMap.ForUi(action);
                Assert.That(id, Does.StartWith("sfx_"), "UI action " + action);
                Assert.That(allIds.Contains(id), Is.True, "UI action " + action + " mapped to unknown id " + id);
            }
        }

        /// <summary>Every <see cref="AudioEventKind"/> maps to a valid <c>sfx_*</c> id in <see cref="SoundMap.AllSoundIds"/>.</summary>
        [Test]
        public void EveryAudioEventKind_MapsToValidSfxId()
        {
            var allIds = new HashSet<string>(SoundMap.AllSoundIds, StringComparer.Ordinal);
            foreach (AudioEventKind kind in Enum.GetValues(typeof(AudioEventKind)))
            {
                string id = SoundMap.ForEvent(kind);
                Assert.That(id, Does.StartWith("sfx_"), "Event kind " + kind);
                Assert.That(allIds.Contains(id), Is.True, "Event kind " + kind + " mapped to unknown id " + id);
            }
        }

        /// <summary>Scan test: every <see cref="CommandKind"/> has a valid <c>sfx_*</c> mapping.</summary>
        [Test]
        public void EveryCommandKind_HasValidSoundMapping()
        {
            var allIds = new HashSet<string>(SoundMap.AllSoundIds, StringComparer.Ordinal);
            foreach (CommandKind kind in Enum.GetValues(typeof(CommandKind)))
            {
                string id = SoundMap.ForCommandSuccess(kind);
                Assert.That(id, Does.StartWith("sfx_"), "Command " + kind);
                Assert.That(allIds.Contains(id), Is.True, "Command " + kind + " mapped to unknown id " + id);
            }
        }

        /// <summary>Scan test: every Era I building with a production recipe has a producer work sound.</summary>
        [Test]
        public void EveryEra1ProducerBuilding_HasValidProducerSound()
        {
            var allIds = new HashSet<string>(SoundMap.AllSoundIds, StringComparer.Ordinal);
            GameContent content = CityTestData.Content();
            int producerCount = 0;

            foreach (BuildingDefinition type in content.Buildings)
            {
                if (type.Levels.All(level => level.Recipe == null))
                {
                    continue;
                }

                producerCount++;
                Assert.That(
                    SoundMap.TryForProducer(type.Id, out string soundId),
                    Is.True,
                    "Producer building '" + type.Id + "' has no sound in SoundMap");
                Assert.That(soundId, Does.StartWith("sfx_"));
                Assert.That(allIds.Contains(soundId), Is.True, "Unknown sound id " + soundId + " for " + type.Id);
            }

            Assert.That(producerCount, Is.GreaterThanOrEqualTo(7), "Expected Era I producer buildings in content fixture");
        }

        /// <summary>Scan test: <see cref="SoundMap.AllSoundIds"/> matches every audio row in <c>docs/assets/requests/AR-M1-08.md</c>.</summary>
        [Test]
        public void AllSoundIds_MatchesArM108AudioRows_AndPendingAssetsStayAccurate()
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string arPath = Path.Combine(repoRoot, "docs", "assets", "requests", "AR-M1-08.md");
            Assert.That(File.Exists(arPath), Is.True, "AR-M1-08.md not found at " + arPath);

            string markdown = File.ReadAllText(arPath);
            var arIds = new HashSet<string>(
                ArAudioIdRegex.Matches(markdown).Cast<Match>().Select(m => m.Groups[1].Value),
                StringComparer.Ordinal);
            var mapIds = new HashSet<string>(SoundMap.AllSoundIds, StringComparer.Ordinal);

            var missingInMap = arIds.Except(mapIds).OrderBy(x => x, StringComparer.Ordinal).ToList();
            var extraInMap = mapIds.Except(arIds).OrderBy(x => x, StringComparer.Ordinal).ToList();
            Assert.That(missingInMap, Is.Empty, "Missing from SoundMap: " + string.Join(", ", missingInMap));
            Assert.That(extraInMap, Is.Empty, "Extra in SoundMap (not in AR-M1-08): " + string.Join(", ", extraInMap));

            string audioDir = Path.Combine(Application.dataPath, "_Project", "Resources", "Audio");
            foreach (string id in mapIds)
            {
                bool delivered = File.Exists(Path.Combine(audioDir, id + ".wav"))
                    || File.Exists(Path.Combine(audioDir, id + ".ogg"))
                    || File.Exists(Path.Combine(audioDir, id + ".mp3"));
                bool pending = PendingAssets.Contains(PendingAssets.Audio, id);
                if (delivered)
                {
                    Assert.That(pending, Is.False, "Delivered audio '" + id + "' must be removed from PendingAssets.Audio");
                }
                else
                {
                    Assert.That(pending, Is.True, "Undelivered audio '" + id + "' must be listed in PendingAssets.Audio");
                }
            }
        }

        /// <summary>Every real <c>AR-M1-08</c> audio clip loads from Resources, streams music/ambience, and fits disk and RAM budgets.</summary>
        [Test]
        public void AllRealAudioAssets_LoadAndFitStyleBudgets()
        {
            string audioDir = Path.Combine(Application.dataPath, "_Project", "Resources", "Audio");
            long totalDiskBytes = 0L;
            long totalSfxRamBytes = 0L;

            foreach (string id in SoundMap.AllSoundIds)
            {
                AudioClip clip = Resources.Load<AudioClip>("Audio/" + id);
                Assert.That(clip, Is.Not.Null, "Audio clip missing from Resources/Audio/" + id);

                bool isLongLoop = id.StartsWith("music_", StringComparison.Ordinal)
                    || id.StartsWith("amb_", StringComparison.Ordinal);
                if (isLongLoop)
                {
                    Assert.That(clip.loadType, Is.EqualTo(AudioClipLoadType.Streaming), "Long loop must stream: " + id);
                }
                else
                {
                    totalSfxRamBytes += AudioMemoryTracker.EstimateDecompressedBytes(clip.samples, clip.channels);
                }

                string path = Path.Combine(audioDir, id + (isLongLoop ? ".ogg" : ".wav"));
                Assert.That(File.Exists(path), Is.True, "Expected file at " + path);
                totalDiskBytes += new FileInfo(path).Length;
            }

            Assert.That(
                AudioMemoryTracker.IsWithinBudget(totalSfxRamBytes, AudioConfig.Default.SfxMemoryBudgetBytes),
                Is.True,
                "Loaded SFX RAM exceeds 16 MB budget: " + totalSfxRamBytes + " bytes");
            Assert.That(
                totalDiskBytes,
                Is.LessThanOrEqualTo(AudioConfig.Default.TotalAudioFileBudgetBytes),
                "Total audio disk size exceeds 30 MB budget: " + totalDiskBytes + " bytes");
        }

        /// <summary><see cref="TimeOfDayClock.BandForHour"/> maps daytime, evening, and night hours including wrap-around.</summary>
        [TestCase(0, TimeOfDayBand.Night)]
        [TestCase(5, TimeOfDayBand.Night)]
        [TestCase(6, TimeOfDayBand.Day)]
        [TestCase(12, TimeOfDayBand.Day)]
        [TestCase(17, TimeOfDayBand.Day)]
        [TestCase(18, TimeOfDayBand.Evening)]
        [TestCase(20, TimeOfDayBand.Evening)]
        [TestCase(21, TimeOfDayBand.Night)]
        [TestCase(23, TimeOfDayBand.Night)]
        [TestCase(24, TimeOfDayBand.Night)]
        [TestCase(-1, TimeOfDayBand.Night)]
        public void TimeOfDayClock_BandForHour_MatchesThresholds(int hour, TimeOfDayBand expected)
        {
            Assert.That(TimeOfDayClock.BandForHour(hour), Is.EqualTo(expected));
        }
    }
}
