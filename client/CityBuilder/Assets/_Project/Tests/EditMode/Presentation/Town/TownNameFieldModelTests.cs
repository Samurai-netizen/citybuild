#nullable enable

using System;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Client.Tests.EditMode.Presentation.Build;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Town
{
    /// <summary>
    /// The town-name field (M1-06): it starts with the town's name, says why a typed name would be refused (the engine's
    /// <c>TownNameRules</c>, the same rules the server checks), and offers Save only for a valid name that differs from the current one.
    /// </summary>
    public sealed class TownNameFieldModelTests
    {
        /// <summary>A city named <paramref name="name"/> (null: not named yet).</summary>
        private static CityState City(string? name)
        {
            return new CityState(0, 1, 1, 500, Array.Empty<Building>(), Array.Empty<ResearchId>(), null, townName: name);
        }

        /// <summary>A field over the real content for a city named <paramref name="name"/>.</summary>
        private static TownNameFieldModel Field(string? name) => new TownNameFieldModel(BuildMenuTestData.Content(), City(name));

        /// <summary>An unnamed town starts with the content's default name; Save is off until the text changes.</summary>
        [Test]
        public void New_StartsWithTheCurrentName()
        {
            TownNameFieldModel field = Field(null);

            Assert.That((field.Text, field.MessageText, field.CanSave), Is.EqualTo(("Newford", string.Empty, false)));
            Assert.That(Field("Ashby").Text, Is.EqualTo("Ashby"));
        }

        /// <summary>Each refusal of the rules has its own sentence, and Save is off while one shows.</summary>
        [TestCase("Ab", "At least 3 characters")]
        [TestCase("Abcdefghijklmnopqrstuvwxy", "At most 24 characters")]
        [TestCase("Ashby!", "Only letters, digits, single spaces, - and '")]
        [TestCase(" Ashby", "Only letters, digits, single spaces, - and '")]
        [TestCase("Admin Town", "That name isn't allowed")]
        public void SetText_ARefusedName_SaysWhy(string text, string message)
        {
            TownNameFieldModel field = Field(null);

            field.SetText(text);

            Assert.That((field.MessageText, field.CanSave), Is.EqualTo((message, false)));
        }

        /// <summary>A valid new name can be saved: the intent is the name as typed.</summary>
        [Test]
        public void TryConfirm_AValidName_GivesTheRenameIntent()
        {
            TownNameFieldModel field = Field(null);

            field.SetText("Ashby on Lea");

            Assert.That((field.MessageText, field.CanSave), Is.EqualTo((string.Empty, true)));
            Assert.That(field.TryConfirm(out CommandIntent? intent), Is.True);
            Assert.That(intent, Is.EqualTo(CommandIntent.RenameCity("Ashby on Lea")));
        }

        /// <summary>Content without town-name rules (the M0 answer) can't name a town: the field says so and never saves.</summary>
        [Test]
        public void New_ContentWithoutRules_SaysNamingIsUnavailable()
        {
            var field = new TownNameFieldModel(CityTestData.SnapshotsContent(), City(null));

            field.SetText("Ashby");

            Assert.That((field.MessageText, field.CanSave, field.TryConfirm(out _)), Is.EqualTo(("This town can't be named yet", false, false)));
        }

        /// <summary>The HUD shows the town's name, else the content's default, else nothing.</summary>
        [Test]
        public void DisplayName_IsTheNameElseTheDefault()
        {
            Assert.That(TownNameFieldModel.DisplayName(BuildMenuTestData.Content(), City("Ashby")), Is.EqualTo("Ashby"));
            Assert.That(TownNameFieldModel.DisplayName(BuildMenuTestData.Content(), City(null)), Is.EqualTo("Newford"));
            Assert.That(TownNameFieldModel.DisplayName(CityTestData.SnapshotsContent(), City(null)), Is.Empty);
        }
    }
}
