#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The city as the server stores it after a request (<c>05</c> Snapshot).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotCityDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotCityDto(long clock, int era, long purse, Dictionary<string, long> totals, SnapshotWorkersDto workers, SnapshotBuildersDto builders, SnapshotResearchDto research, List<SnapshotBuildingDto> buildings, List<SnapshotRoadDto> roads, List<SnapshotTripDto> trips, List<SnapshotCourierDto> couriers, List<SnapshotRouteDto> routes, List<SnapshotDeliveryLineDto> deliveryLines)
        {
            Clock = clock;
            Era = era;
            Purse = purse;
            Totals = totals;
            Workers = workers;
            Builders = builders;
            Research = research;
            Buildings = buildings;
            Roads = roads;
            Trips = trips;
            Couriers = couriers;
            Routes = routes;
            DeliveryLines = deliveryLines;
        }

        /// <summary>The city clock in seconds; display prediction starts from it.</summary>
        public long Clock { get; }

        /// <summary>The city's era number.</summary>
        public int Era { get; }

        /// <summary>The coins: the currency, in no building (CR-0008).</summary>
        public long Purse { get; }

        /// <summary>Whether the city holds its charter (Era I complete, M1-02); <c>null</c> in an answer without it, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public bool? Chartered { get; private set; }

        /// <summary>
        /// The letters of the map's open areas, sorted (M1-03); empty for content without a map; <c>null</c> in an answer without the member,
        /// and then left out.
        /// </summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<string>? OpenAreas { get; private set; }

        /// <summary>Map discovery state when the server uses individual tile surveys.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public SnapshotSurveyDto? Survey { get; private set; }

        /// <summary>Item id to the city's total, every item of the content (stores, loads, the purse; CR-0008).</summary>
        public Dictionary<string, long> Totals { get; }

        /// <summary>Provided, assigned and free workers.</summary>
        public SnapshotWorkersDto Workers { get; }

        /// <summary>Builder slots and how many are busy.</summary>
        public SnapshotBuildersDto Builders { get; }

        /// <summary>The running research and the completed ones.</summary>
        public SnapshotResearchDto Research { get; }

        /// <summary>The buildings, sorted by id.</summary>
        public List<SnapshotBuildingDto> Buildings { get; }

        /// <summary>The road tiles, sorted by column, then row (CR-0008).</summary>
        public List<SnapshotRoadDto> Roads { get; }

        /// <summary>The manual trips under way, sorted by id (CR-0008).</summary>
        public List<SnapshotTripDto> Trips { get; }

        /// <summary>The couriers, sorted by station id, then slot (CR-0008).</summary>
        public List<SnapshotCourierDto> Couriers { get; }

        /// <summary>The courier stations' routes, sorted by station id, then slot (CR-0008).</summary>
        public List<SnapshotRouteDto> Routes { get; }

        /// <summary>The couriers' delivery queues, sorted by station id, slot, then line id (CR-0008 amendment 1).</summary>
        public List<SnapshotDeliveryLineDto> DeliveryLines { get; }

        /// <summary>The city's Chronicle (M1-04); <c>null</c> in an answer without it, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public SnapshotChronicleDto? Chronicle { get; private set; }

        /// <summary>
        /// Decoration id to how many the city owns and has not placed (M1-04; M1-06 places them); <c>null</c> in an answer without the member,
        /// and then left out.
        /// </summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, long>? Decorations { get; private set; }

        /// <summary>The city's order board and caravan (M1-05); <c>null</c> in an answer without it, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public SnapshotOrdersDto? Orders { get; private set; }

        /// <summary>
        /// The town's name (M1-06): the player's, else the content's default; <c>null</c> in an answer without it (or for content where no
        /// town can be named), and then left out.
        /// </summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public string? TownName { get; private set; }

        /// <summary>The decorations standing on the map, by column, then row (M1-06); <c>null</c> in an answer without the member, and then left out.</summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public List<SnapshotPlacedDecorationDto>? PlacedDecorations { get; private set; }
    }
}
