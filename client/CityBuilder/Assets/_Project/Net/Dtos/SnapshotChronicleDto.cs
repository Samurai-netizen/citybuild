#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The city's Chronicle (<c>05</c> Snapshot → <c>city.chronicle</c>, M1-04): the open chapter and every goal of every opened chapter.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotChronicleDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotChronicleDto(int openChapter, List<SnapshotGoalDto> goals)
        {
            OpenChapter = openChapter;
            Goals = goals;
        }

        /// <summary>The number of the open chapter; 0 before the first opens.</summary>
        public int OpenChapter { get; }

        /// <summary>Every goal of every opened chapter, in content order.</summary>
        public List<SnapshotGoalDto> Goals { get; }
    }
}
