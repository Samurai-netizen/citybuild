#nullable enable

using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>
    /// Architecture test confirming that day/night lighting and ambient life stay strictly in Presentation and never leak
    /// into the deterministic simulation engine or client Core (M1-08 part C).
    /// </summary>
    public sealed class LifeArchitectureTests
    {
        /// <summary>Scans <c>shared/Simulation/</c> and <c>Core/</c> for forbidden references to Life, DayNight, or <c>DateTime.Now</c>.</summary>
        [Test]
        public void SimulationAndCore_HaveNoReferencesToLifeOrDayNightOrDeviceClock()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string simDir = Path.Combine(projectRoot, "shared", "Simulation");
            string coreDir = Path.Combine(Application.dataPath, "_Project", "Core");

            AssertNoForbiddenReferences(simDir, new[] { "Presentation.Life", "DayNight", "DateTime.Now" });
            AssertNoForbiddenReferences(coreDir, new[] { "Presentation.Life", "DayNight", "DateTime.Now" });
        }

        /// <summary>Fails if any <c>.cs</c> file under <paramref name="directory"/> contains one of <paramref name="tokens"/>.</summary>
        private static void AssertNoForbiddenReferences(string directory, string[] tokens)
        {
            Assert.That(Directory.Exists(directory), Is.True, $"Directory not found: {directory}");
            string[] files = Directory.GetFiles(directory, "*.cs", SearchOption.AllDirectories);
            Assert.That(files.Length, Is.GreaterThan(0), $"No C# files found under: {directory}");

            foreach (string file in files)
            {
                string content = File.ReadAllText(file);
                foreach (string token in tokens)
                {
                    Assert.That(
                        content.IndexOf(token, StringComparison.Ordinal),
                        Is.LessThan(0),
                        $"Forbidden token '{token}' found in {file}. Day/night and ambient life must stay Presentation-only.");
                }
            }
        }
    }
}
