#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One chapter of the Chronicle in <c>GET /content</c> (M1-04): its number, its name and its goals in the order they are shown.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentChapterDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentChapterDto(int number, string name, List<ContentGoalDto> goals)
        {
            Number = number;
            Name = name;
            Goals = goals;
        }

        /// <summary>The chapter's number, from 1.</summary>
        public int Number { get; }

        /// <summary>Its display name.</summary>
        public string Name { get; }

        /// <summary>Its goals, in the order they are shown.</summary>
        public List<ContentGoalDto> Goals { get; }
    }
}
