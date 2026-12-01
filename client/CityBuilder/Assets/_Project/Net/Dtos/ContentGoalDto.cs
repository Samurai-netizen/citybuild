#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One goal of a chapter in <c>GET /content</c> (M1-04): who speaks it, what completes it and what it pays.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentGoalDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentGoalDto(string id, string advisor, ContentGoalConditionDto condition, long? coins, string? decoration)
        {
            Id = id;
            Advisor = advisor;
            Condition = condition;
            Coins = coins;
            Decoration = decoration;
        }

        /// <summary>The goal's content id, such as <c>c1_cottage</c>.</summary>
        public string Id { get; }

        /// <summary>The advisor's content id, such as <c>builder</c> (the name and the portrait are M1-07's).</summary>
        public string Advisor { get; }

        /// <summary>What completes the goal.</summary>
        public ContentGoalConditionDto Condition { get; }

        /// <summary>The coins the reward pays, or <c>null</c> for none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? Coins { get; }

        /// <summary>The id of the decoration the reward gives, or <c>null</c> for none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Decoration { get; }
    }
}
