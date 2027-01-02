#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Turns the <c>GET /content</c> answer into the engine's <see cref="GameContentData"/>, the input of the validating
    /// <c>GameContentFactory</c> (<c>05</c> Content: "Complete for the client"). It copies; it checks nothing, because the factory is the one
    /// place that decides whether content is valid, on the server and here alike. The one change of spelling is the building kind: the
    /// response says <c>House</c> or <c>CourierStation</c>, the content file <c>house</c> or <c>courierStation</c>. The response's extra
    /// members (<c>unlockedBy</c>, <c>timeScale</c>) have no place in the data and are left out.
    /// </summary>
    public static class ContentMapper
    {
        /// <summary>Maps the whole answer.</summary>
        /// <param name="response">The decoded answer; its members are all set (the DTOs require them).</param>
        /// <returns>The data for <c>GameContentFactory.Create</c>.</returns>
        public static GameContentData ToData(ContentResponseDto response)
        {
            if (response == null)
            {
                throw new ArgumentNullException(nameof(response));
            }

            return new GameContentData
            {
                ContentVersion = response.ContentVersion,
                Rules = ToData(response.Rules),
                StartingCity = new StartingCityData { Era = response.StartingCity.Era, Purse = response.StartingCity.Purse },
                Eras = response.Eras.ConvertAll(era => (EraData?)new EraData { Number = era.Number, Id = era.Id, Name = era.Name }),
                Items = response.Items.ConvertAll(item => (ItemData?)ToData(item)),
                Buildings = response.Buildings.ConvertAll(building => (BuildingData?)ToData(building)),
                Research = response.Research.ConvertAll(research => (ResearchData?)ToData(research)),
                Roads = response.Roads.ConvertAll(level => (RoadLevelData?)new RoadLevelData
                {
                    Level = level.Level,
                    Name = level.Name,
                    TileMillis = level.TileMillis,
                    Cost = Quantities(level.Cost),
                }),
                AmountPresets = response.AmountPresets.ConvertAll(preset => (AmountPresetData?)new AmountPresetData
                {
                    Id = preset.Id,
                    Name = preset.Name,
                    Percent = preset.Percent,
                }),
                Map = response.Map == null ? null : ToData(response.Map),
                Bridge = response.Bridge == null
                    ? null
                    : new BridgeData { Name = response.Bridge.Name, TileMillis = response.Bridge.TileMillis, Cost = Quantities(response.Bridge.Cost) },
                Decorations = response.Decorations?.ConvertAll(decoration => (DecorationData?)new DecorationData { Id = decoration.Id, Name = decoration.Name }),
                Chapters = response.Chapters?.ConvertAll(chapter => (ChapterData?)ToData(chapter)),
                Orders = response.Orders == null ? null : ToData(response.Orders),
                TownName = response.TownName == null
                    ? null
                    : new TownNameData
                    {
                        MinLength = response.TownName.MinLength,
                        MaxLength = response.TownName.MaxLength,
                        Deny = response.TownName.Deny.ConvertAll(word => (string?)word),
                        DefaultName = response.TownName.DefaultName,
                    },
            };
        }

        /// <summary>The merchant orders in the content file's form (M1-05): the board, the prices, the merchants, the tiers and the caravan.</summary>
        /// <param name="orders">The answer's orders.</param>
        /// <returns>The engine's orders data.</returns>
        private static OrdersData ToData(ContentOrdersDto orders)
        {
            return new OrdersData
            {
                Building = orders.Building,
                Slots = orders.Slots,
                DaySeconds = orders.DaySeconds,
                DayStartSecond = orders.DayStartSecond,
                ShapeBudget = orders.ShapeBudget,
                SmallOrderSharePermille = orders.SmallOrderSharePermille,
                StorageReserve = orders.StorageReserve,
                Prices = Quantities(orders.Prices),
                Merchants = orders.Merchants.ConvertAll(merchant => (MerchantData?)new MerchantData
                {
                    Id = merchant.Id,
                    Name = merchant.Name,
                    Items = merchant.Items.ConvertAll(item => (string?)item),
                }),
                Mixer = orders.Mixer,
                Tiers = orders.Tiers.ConvertAll(tier => (OrderTierData?)ToData(tier)),
                Caravan = new CaravanData
                {
                    Merchant = orders.Caravan.Merchant,
                    Kinds = ToData(orders.Caravan.Kinds),
                    AmountFactor = orders.Caravan.AmountFactor,
                    MarkupPermille = orders.Caravan.MarkupPermille,
                    DecorationEvery = orders.Caravan.DecorationEvery,
                    Decorations = orders.Caravan.Decorations.ConvertAll(decoration => (string?)decoration),
                },
            };
        }

        /// <summary>One order tier (M1-05), its amounts by item id.</summary>
        /// <param name="tier">The answer's tier.</param>
        /// <returns>The engine's tier data.</returns>
        private static OrderTierData ToData(ContentOrderTierDto tier)
        {
            var amounts = new Dictionary<string, RangeData?>(tier.Amounts.Count);
            foreach (KeyValuePair<string, ContentRangeDto> amount in tier.Amounts)
            {
                amounts[amount.Key] = ToData(amount.Value);
            }

            return new OrderTierData
            {
                FromChapter = tier.FromChapter,
                Merchants = tier.Merchants.ConvertAll(merchant => (string?)merchant),
                Kinds = ToData(tier.Kinds),
                Amounts = amounts,
                MarkupPermille = ToData(tier.MarkupPermille),
                RefillSeconds = tier.RefillSeconds,
            };
        }

        /// <summary>A range of the orders (M1-05).</summary>
        /// <param name="range">The answer's range.</param>
        /// <returns>The engine's range data.</returns>
        private static RangeData ToData(ContentRangeDto range)
        {
            return new RangeData { Min = range.Min, Max = range.Max };
        }

        /// <summary>A chapter of the Chronicle in the content file's form, its goals in the answer's order (M1-04).</summary>
        /// <param name="chapter">The answer's chapter.</param>
        /// <returns>The engine's chapter data.</returns>
        private static ChapterData ToData(ContentChapterDto chapter)
        {
            return new ChapterData
            {
                Number = chapter.Number,
                Name = chapter.Name,
                Goals = chapter.Goals.ConvertAll(goal => (GoalData?)new GoalData
                {
                    Id = goal.Id,
                    Advisor = goal.Advisor,
                    Coins = goal.Coins,
                    Decoration = goal.Decoration,
                    Condition = new GoalConditionData
                    {
                        Kind = goal.Condition.Kind,
                        Building = goal.Condition.Building,
                        MinLevel = goal.Condition.MinLevel,
                        Count = goal.Condition.Count,
                        Item = goal.Condition.Item,
                        Research = goal.Condition.Research,
                        Road = goal.Condition.Road,
                    },
                }),
            };
        }

        /// <summary>The map in the content file's form: the same rows of terrain and area letters (M1-03).</summary>
        /// <param name="map">The answer's map.</param>
        /// <returns>The engine's map data.</returns>
        private static MapData ToData(ContentMapDto map)
        {
            return new MapData
            {
                Id = map.Id,
                StartArea = map.StartArea,
                RoughTileMillis = map.RoughTileMillis,
                Tiles = map.Tiles.ConvertAll(row => (string?)row),
                Areas = map.Areas.ConvertAll(row => (string?)row),
                Survey = map.Survey,
            };
        }

        /// <summary>The global rules; <c>timeScale</c> is the server clock's speed and is not content.</summary>
        private static GameRulesData ToData(ContentRulesDto rules)
        {
            return new GameRulesData
            {
                GridWidth = rules.GridWidth,
                GridHeight = rules.GridHeight,
                BuilderSlots = rules.BuilderSlots,
                BuilderQueueLength = rules.BuilderQueueLength,
                ResearchSlots = rules.ResearchSlots,
                MinCycleSeconds = rules.MinCycleSeconds,
                MaxLaborReductionPermille = rules.MaxLaborReductionPermille,
                GroundTileMillis = rules.GroundTileMillis,
                CrossingSpeedPermille = rules.CrossingSpeedPermille,
                BuildingTilesUseRoadSpeed = rules.BuildingTilesUseRoadSpeed,
                MinWalkSeconds = rules.MinWalkSeconds,
                MaxWalkBonusPermille = rules.MaxWalkBonusPermille,
                TripCarryLimit = rules.TripCarryLimit,
                MaxRouteStops = rules.MaxRouteStops,
                MaxStopActions = rules.MaxStopActions,
                MaxDeliveryLines = rules.MaxDeliveryLines,
                RouteBuilding = rules.RouteBuilding,
                DemolishRefundPermille = rules.DemolishRefundPermille,
                CancelResearchRefundPermille = rules.CancelResearchRefundPermille,
                ResearchBaselineWorkers = rules.ResearchBaselineWorkers,
            };
        }

        /// <summary>One item.</summary>
        private static ItemData ToData(ContentItemDto item)
        {
            return new ItemData { Id = item.Id, Name = item.Name, Era = item.Era, Currency = item.Currency, Tradable = item.Tradable };
        }

        /// <summary>One building type with its levels.</summary>
        private static BuildingData ToData(ContentBuildingDto building)
        {
            return new BuildingData
            {
                Id = building.Id,
                Name = building.Name,
                Kind = KindText(building.Kind),
                Era = building.Era,
                AvailableAtStart = building.AvailableAtStart,
                MaxPerCity = building.MaxPerCity,
                Cost = Quantities(building.Cost),
                BuildSeconds = building.BuildSeconds,
                BaseMaxLevel = building.BaseMaxLevel,
                Site = SiteText(building.Site),
                Demolishable = building.Demolishable,
                Levels = building.Levels.ConvertAll(level => (BuildingLevelData?)ToData(level)),
            };
        }

        /// <summary>
        /// One building level; a level without a recipe, a store, a carry limit or stamina, and level 1 without an upgrade cost, keep those null.
        /// </summary>
        private static BuildingLevelData ToData(ContentBuildingLevelDto level)
        {
            return new BuildingLevelData
            {
                Level = level.Level,
                MaxWorkers = level.MaxWorkers,
                WorkersProvided = level.WorkersProvided,
                Recipe = level.Recipe == null
                    ? null
                    : new RecipeData { Inputs = Quantities(level.Recipe.Inputs), Outputs = Quantities(level.Recipe.Outputs), Labor = level.Recipe.Labor },
                Storage = level.Storage == null ? null : Quantities(level.Storage),
                CarryLimit = level.CarryLimit,
                StaminaSeconds = level.StaminaSeconds,
                UpgradeCost = level.UpgradeCost == null ? null : Quantities(level.UpgradeCost),
                UpgradeSeconds = level.UpgradeSeconds,
            };
        }

        /// <summary>One research node with its effects.</summary>
        private static ResearchData ToData(ContentResearchDto research)
        {
            return new ResearchData
            {
                Id = research.Id,
                Name = research.Name,
                Era = research.Era,
                Cost = Quantities(research.Cost),
                DurationSeconds = research.DurationSeconds,
                Prerequisites = research.Prerequisites.ConvertAll(prerequisite => (string?)prerequisite),
                Effects = research.Effects.ConvertAll(effect => (ResearchEffectData?)ToData(effect)),
            };
        }

        /// <summary>One effect; members its type does not use stay null, as the response writes them.</summary>
        private static ResearchEffectData ToData(ContentResearchEffectDto effect)
        {
            return new ResearchEffectData
            {
                Type = EffectTypeText(effect.Type),
                Building = effect.Building,
                Item = effect.Item,
                Permille = effect.Permille,
                Amount = effect.Amount,
                Mode = effect.Mode,
                Area = effect.Area,
            };
        }

        /// <summary>A copy of an item-to-quantity map with nullable values, the shape the data classes use.</summary>
        private static Dictionary<string, long?> Quantities(Dictionary<string, long> quantities)
        {
            var copy = new Dictionary<string, long?>(quantities.Count);
            foreach (KeyValuePair<string, long> pair in quantities)
            {
                copy[pair.Key] = pair.Value;
            }

            return copy;
        }

        /// <summary>The content file's spelling of a kind.</summary>
        private static string KindText(BuildingKindDto kind)
        {
            switch (kind)
            {
                case BuildingKindDto.House:
                    return "house";
                case BuildingKindDto.Producer:
                    return "producer";
                case BuildingKindDto.Warehouse:
                    return "warehouse";
                case BuildingKindDto.CourierStation:
                    return "courierStation";
                case BuildingKindDto.SurveyStation:
                    return "surveyStation";
                case BuildingKindDto.Science:
                    return "science";
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "A building kind the client does not know.");
            }
        }

        /// <summary>The content file's spelling of a building site (the same as the response's), or <c>null</c> for a type without one (M1-03).</summary>
        private static string? SiteText(BuildingSiteDto? site)
        {
            switch (site)
            {
                case null:
                    return null;
                case BuildingSiteDto.NearForest:
                    return "nearForest";
                case BuildingSiteDto.NearRock:
                    return "nearRock";
                case BuildingSiteDto.FertileSoil:
                    return "fertileSoil";
                default:
                    throw new ArgumentOutOfRangeException(nameof(site), site, "A building site the client does not know.");
            }
        }

        /// <summary>The content file's spelling of an effect type (the same as the response's).</summary>
        private static string EffectTypeText(ResearchEffectTypeDto type)
        {
            switch (type)
            {
                case ResearchEffectTypeDto.UnlockBuilding:
                    return "unlockBuilding";
                case ResearchEffectTypeDto.LaborReduction:
                    return "laborReduction";
                case ResearchEffectTypeDto.StorageCapBonus:
                    return "storageCapBonus";
                case ResearchEffectTypeDto.UnlockAmountMode:
                    return "unlockAmountMode";
                case ResearchEffectTypeDto.WalkSpeedBonus:
                    return "walkSpeedBonus";
                case ResearchEffectTypeDto.MaxLevelBonus:
                    return "maxLevelBonus";
                case ResearchEffectTypeDto.BuilderSlotBonus:
                    return "builderSlotBonus";
                case ResearchEffectTypeDto.GrantCharter:
                    return "grantCharter";
                case ResearchEffectTypeDto.OpenLand:
                    return "openLand";
                case ResearchEffectTypeDto.UnlockBridge:
                    return "unlockBridge";
                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "An effect type the client does not know.");
            }
        }
    }
}
