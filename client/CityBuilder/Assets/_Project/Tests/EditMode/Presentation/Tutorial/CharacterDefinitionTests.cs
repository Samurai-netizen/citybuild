#nullable enable

using CityBuilder.Client.Presentation.Characters;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>Verifies that a new character can be supplied as data and pose fallback stays with that character.</summary>
    public sealed class CharacterDefinitionTests
    {
        /// <summary>A sample character independent of the tutorial cast.</summary>
        private const string Example = @"{""nameKey"":""character.guide_example"",""poses"":[
            {""id"":""calm"",""resource"":""UI/Portraits/example_calm""},
            {""id"":""directing"",""resource"":""UI/Portraits/example_directing""}]}";

        /// <summary>A localized speaker and its requested pose are selected directly from the resource.</summary>
        [Test]
        public void NewCharacterUsesTheSuppliedNameAndPose()
        {
            CharacterDefinition character = CharacterDefinition.FromJson(Example);

            Assert.That(character.NameKey, Is.EqualTo("character.guide_example"));
            Assert.That(character.FindPortrait("directing", _ => true), Is.EqualTo("UI/Portraits/example_directing"));
        }

        /// <summary>An unavailable file falls back to calm and then to the initials displayed by the view.</summary>
        [Test]
        public void MissingPoseTriesCalmBeforeInitials()
        {
            CharacterDefinition character = CharacterDefinition.FromJson(Example);

            Assert.That(character.FindPortrait("directing", path => path.EndsWith("_calm", System.StringComparison.Ordinal)),
                Is.EqualTo("UI/Portraits/example_calm"));
            Assert.That(character.FindPortrait("glad", _ => false), Is.Null);
        }

        /// <summary>Every shipped advisor can show all three new textures through its actual resource definition.</summary>
        [TestCase("builder")]
        [TestCase("merchant")]
        [TestCase("scribe")]
        [TestCase("courier")]
        public void AdvisorDefinitionLoadsThreeNewPoses(string id)
        {
            TextAsset definition = Resources.Load<TextAsset>("UI/Characters/" + id);
            Assert.That(definition, Is.Not.Null, id);
            CharacterDefinition character = CharacterDefinition.FromJson(definition.text);

            foreach (string pose in new[] { "calm", "directing", "glad" })
            {
                string? path = character.FindPortrait(pose, resource => Resources.Load<Texture2D>(resource) != null);
                Assert.That(path, Is.EqualTo($"UI/Portraits/Guides/{id}_{pose}"), pose);
                Texture2D texture = Resources.Load<Texture2D>(path);
                Assert.That(texture.width, Is.EqualTo(512), pose);
                Assert.That(texture.height, Is.EqualTo(512), pose);
            }
        }
    }
}
