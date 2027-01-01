#nullable enable

using System;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Characters
{
    /// <summary>A character resource with localized identity and named portrait poses.</summary>
    [Serializable]
    public sealed class CharacterDefinition
    {
        /// <summary>One pose and its optional alternate texture.</summary>
        [Serializable]
        private sealed class Pose
        {
            /// <summary>The pose name used by dialogue.</summary>
            public string id = string.Empty;

            /// <summary>The primary texture path under Resources.</summary>
            public string resource = string.Empty;

            /// <summary>An alternate texture of the same pose, for gradual art delivery.</summary>
            public string alternate = string.Empty;
        }

        /// <summary>The localized name.</summary>
        [SerializeField] private string nameKey = string.Empty;

        /// <summary>The localized initials shown when no texture resolves.</summary>
        [SerializeField] private string initialsKey = string.Empty;

        /// <summary>The poses delivered for this character.</summary>
        [SerializeField] private Pose[] poses = Array.Empty<Pose>();

        /// <summary>Deserializes a character resource.</summary>
        public static CharacterDefinition FromJson(string json) => JsonUtility.FromJson<CharacterDefinition>(json);

        /// <summary>The key used to localize the speaker name.</summary>
        public string NameKey => nameKey;

        /// <summary>The key used to localize the speaker initials.</summary>
        public string InitialsKey => initialsKey;

        /// <summary>Returns the first available portrait, or null when the view should show initials.</summary>
        public string? FindPortrait(string pose, Func<string, bool> available) =>
            FindExact(pose, available) ?? (pose == "calm" ? null : FindExact("calm", available));

        /// <summary>Finds art for one requested pose without substituting a different pose.</summary>
        private string? FindExact(string pose, Func<string, bool> available)
        {
            foreach (Pose entry in poses)
            {
                if (entry.id != pose)
                {
                    continue;
                }

                if (entry.resource.Length != 0 && available(entry.resource))
                {
                    return entry.resource;
                }

                if (entry.alternate.Length != 0 && available(entry.alternate))
                {
                    return entry.alternate;
                }
            }

            return null;
        }
    }
}
