#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Characters
{
    /// <summary>A character resource with localization and independent portrait poses.</summary>
    public sealed class CharacterDefinition
    {
        /// <summary>Deserializes a character resource.</summary>
        public static CharacterDefinition FromJson(string json) => throw new NotImplementedException();

        /// <summary>The key used to localize the speaker name.</summary>
        public string NameKey => throw new NotImplementedException();

        /// <summary>Returns the first available portrait, or null when the view should show initials.</summary>
        public string? FindPortrait(string pose, Func<string, bool> available) => throw new NotImplementedException();
    }
}
