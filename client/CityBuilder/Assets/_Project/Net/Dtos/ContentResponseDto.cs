#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The answer of <c>GET /api/v1/content</c> (<c>05</c> Content): all game numbers, the same for every player. The client builds its <c>GameContent</c> from it and never keeps numbers of its own.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentResponseDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentResponseDto(string contentVersion, ContentRulesDto rules, ContentStartingCityDto startingCity, List<ContentEraDto> eras, List<ContentItemDto> items, List<ContentBuildingDto> buildings, List<ContentResearchDto> research, List<ContentRoadLevelDto> roads, List<ContentAmountPresetDto> amountPresets)
        {
            ContentVersion = contentVersion;
            Rules = rules;
            StartingCity = startingCity;
            Eras = eras;
            Items = items;
            Buildings = buildings;
            Research = research;
            Roads = roads;
            AmountPresets = amountPresets;
        }

        /// <summary>The version of the numbers.</summary>
        public string ContentVersion { get; }

        /// <summary>The game rules.</summary>
        public ContentRulesDto Rules { get; }

        /// <summary>The starter city.</summary>
        public ContentStartingCityDto StartingCity { get; }

        /// <summary>The eras, by number.</summary>
        public List<ContentEraDto> Eras { get; }

        /// <summary>The items, by id.</summary>
        public List<ContentItemDto> Items { get; }

        /// <summary>The building types, by id.</summary>
        public List<ContentBuildingDto> Buildings { get; }

        /// <summary>The research nodes, by id.</summary>
        public List<ContentResearchDto> Research { get; }

        /// <summary>The road levels, by level.</summary>
        public List<ContentRoadLevelDto> Roads { get; }

        /// <summary>The amount presets, by id (CR-0008).</summary>
        public List<ContentAmountPresetDto> AmountPresets { get; }

        /// <summary>The map every city stands on (M1-03); <c>null</c> when the answer has none (every tile grass, every tile open), and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public ContentMapDto? Map { get; private set; }

        /// <summary>The bridge (M1-03); <c>null</c> when the answer has none, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public ContentBridgeDto? Bridge { get; private set; }

        /// <summary>The decorations by id (M1-04); <c>null</c> when the answer has none (content without a Chronicle), and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<ContentDecorationDto>? Decorations { get; private set; }

        /// <summary>The Chronicle's chapters by number (M1-04); <c>null</c> when the answer has none, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<ContentChapterDto>? Chapters { get; private set; }

        /// <summary>The merchant orders (M1-05); <c>null</c> when the answer has none (content without an order board), and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public ContentOrdersDto? Orders { get; private set; }

        /// <summary>The town-name rules (M1-06); <c>null</c> when the answer has none (no town can be named), and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public ContentTownNameDto? TownName { get; private set; }
    }
}
