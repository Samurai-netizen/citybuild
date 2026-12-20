#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Hud
{
    /// <summary>
    /// What the HUD says, without a screen: one <see cref="ItemChipModel"/> per item of the city's eras, the workers (free / provided), the builders
    /// (busy / slots), the <see cref="ResearchRingModel"/>, the era's name and the connection indicator. It follows the displayed city
    /// (<see cref="Update"/>, once a second) and the connection state, and reads nothing else, so it can only show what the engine computed from the
    /// server's snapshot. It decides nothing and sends nothing. <see cref="Changed"/> is raised only when a value differs, so a second in which only the
    /// clock moved redraws nothing.
    /// </summary>
    public sealed class HudModel
    {
        /// <summary>The game content the names, caps and rates come from.</summary>
        private readonly GameContent _content;

        /// <summary>The chips, replaced as a whole when any of them changed.</summary>
        private IReadOnlyList<ItemChipModel> _chips;

        /// <summary>Creates the model for <paramref name="city"/> and <paramref name="connection"/>.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> or <paramref name="city"/> is null.</exception>
        public HudModel(GameContent content, CityState city, ConnectionState connection)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            Discoveries = DiscoveryText(city);
            BuildingCount = city.Buildings.Count;
            _chips = MakeChips(content, city);
            WorkersText = WorkersTextFor(content, city);
            BuildersText = BuildersTextFor(content, city);
            RestingText = RestingTextFor(city);
            Research = ResearchRingModel.Create(content, city);
            EraName = EraNameFor(content, city);
            TownName = TownNameFieldModel.DisplayName(content, city);
            ConnectionText = ConnectionTextFor(connection);
            ConnectionLevel = ConnectionLevelFor(connection);
        }

        /// <summary>Finished research topics out of all topics in the current era.</summary>
        public string Discoveries { get; private set; }

        /// <summary>Sites and buildings in the displayed city.</summary>
        public int BuildingCount { get; private set; }

        /// <summary>Count only topics belonging to the displayed era.</summary>
        private string DiscoveryText(CityState city)
        {
            int done = 0;
            int total = 0;
            foreach (ResearchDefinition topic in _content.Research)
            {
                if (topic.Era == city.Era)
                {
                    total++;
                    if (city.HasCompletedResearch(topic.Id))
                    {
                        done++;
                    }
                }
            }

            return Loc.Format("about.progress", done, total);
        }

        /// <summary>The town's name (M1-06): the city's from the snapshot, else the content's default, else empty.</summary>
        public string TownName { get; private set; }

        /// <summary>The passive "next" upcoming event strip text (M1-11 part C); empty when no event is scheduled.</summary>
        public string NextEventText { get; private set; } = string.Empty;

        /// <summary>Updates <see cref="NextEventText"/> and raises <see cref="Changed"/> if the text differs.</summary>
        /// <param name="text">Formatted next-event text, or empty to hide the strip.</param>
        public void SetNextEvent(string? text)
        {
            string normalized = text ?? string.Empty;
            if (normalized == NextEventText)
            {
                return;
            }

            NextEventText = normalized;
            Changed?.Invoke();
        }

        /// <summary>Raised after any value changed; never when an update changes nothing.</summary>
        public event Action? Changed;

        /// <summary>The notice that couriers rest, such as <c>2 couriers resting</c>; empty (the notice is hidden) when none does.</summary>
        public string RestingText { get; private set; }

        /// <summary>The item chips, in the content's order.</summary>
        public IReadOnlyList<ItemChipModel> Chips => _chips;

        /// <summary>The free workers out of the workers the houses provide, such as <c>6 / 8</c>.</summary>
        public string WorkersText { get; private set; }

        /// <summary>The busy builders out of the builder slots, such as <c>1 / 2</c>.</summary>
        public string BuildersText { get; private set; }

        /// <summary>The running research: its name, time left and progress (the HUD's research chip and its gold bar).</summary>
        public ResearchRingModel Research { get; private set; }

        /// <summary>The name of the city's era, such as <c>Early Middle Ages</c>.</summary>
        public string EraName { get; private set; }

        /// <summary>The connection in a word, such as <c>Online</c> or <c>Offline</c>.</summary>
        public string ConnectionText { get; private set; }

        /// <summary>How the connection indicator is coloured.</summary>
        public ConnectionLevel ConnectionLevel { get; private set; }

        /// <summary>
        /// Makes every value again for <paramref name="city"/> and <paramref name="connection"/>. Raises <see cref="Changed"/> when any differs.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Update(CityState city, ConnectionState connection)
        {
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            string discoveries = DiscoveryText(city);
            bool changed = discoveries != Discoveries || BuildingCount != city.Buildings.Count;
            Discoveries = discoveries;
            BuildingCount = city.Buildings.Count;

            IReadOnlyList<ItemChipModel> chips = MakeChips(_content, city);
            bool chipsChanged = chips.Count != _chips.Count;
            for (int index = 0; !chipsChanged && index < chips.Count; index++)
            {
                chipsChanged = !chips[index].Equals(_chips[index]);
            }

            if (chipsChanged)
            {
                _chips = chips;
                changed = true;
            }

            string workers = WorkersTextFor(_content, city);
            if (workers != WorkersText)
            {
                WorkersText = workers;
                changed = true;
            }

            string builders = BuildersTextFor(_content, city);
            if (builders != BuildersText)
            {
                BuildersText = builders;
                changed = true;
            }

            string resting = RestingTextFor(city);
            if (resting != RestingText)
            {
                RestingText = resting;
                changed = true;
            }

            ResearchRingModel research = ResearchRingModel.Create(_content, city);
            if (!research.Equals(Research))
            {
                Research = research;
                changed = true;
            }

            string town = TownNameFieldModel.DisplayName(_content, city);
            if (town != TownName)
            {
                TownName = town;
                changed = true;
            }

            string era = EraNameFor(_content, city);
            if (era != EraName)
            {
                EraName = era;
                changed = true;
            }

            string connectionText = ConnectionTextFor(connection);
            if (connectionText != ConnectionText)
            {
                ConnectionText = connectionText;
                changed = true;
            }

            ConnectionLevel level = ConnectionLevelFor(connection);
            if (level != ConnectionLevel)
            {
                ConnectionLevel = level;
                changed = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// One chip for every item that belongs to the city's era or an earlier one: the currency first (the purse), then the others in the
        /// content's order (the server sends them by id, so without this Bread would come before Coins in Era I; M1-02).
        /// </summary>
        private static IReadOnlyList<ItemChipModel> MakeChips(GameContent content, CityState city)
        {
            var chips = new List<ItemChipModel>();
            foreach (ItemDefinition item in content.Items)
            {
                if (item.Era <= city.Era)
                {
                    ItemChipModel chip = ItemChipModel.Create(content, city, item);
                    if (item.IsCurrency)
                    {
                        chips.Insert(0, chip);
                    }
                    else
                    {
                        chips.Add(chip);
                    }
                }
            }

            return chips;
        }

        /// <summary><c>6 / 8</c>: the workers no building holds, out of the workers the houses provide.</summary>
        private static string WorkersTextFor(GameContent content, CityState city)
        {
            return Fraction(CityQueries.FreeWorkers(city, content), CityQueries.WorkersProvided(city, content));
        }

        /// <summary>
        /// <c>1 / 2</c>: the builders at work, out of the city's builder slots (research included); with orders in the builder queue,
        /// <c>2 / 2 · 1 queued</c> (CR-0013).
        /// </summary>
        private static string BuildersTextFor(GameContent content, CityState city)
        {
            string text = Fraction(CityQueries.BuildersBusy(city), CityQueries.BuilderSlots(city, content));
            int queued = CityQueries.QueuedOrders(city);
            return queued == 0 ? text : Loc.Format("hud.builders_queued", text, queued.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The notice while couriers rest; empty when none does.</summary>
        private static string RestingTextFor(CityState city)
        {
            int resting = 0;
            for (int i = 0; i < city.Couriers.Count; i++)
            {
                if (city.Couriers[i].State == CourierState.Resting)
                {
                    resting++;
                }
            }

            if (resting == 0)
            {
                return string.Empty;
            }

            return Loc.Plural("hud.couriers_resting", resting);
        }

        /// <summary>The era's localized name; <c>Era 2</c> / <c>Эпоха 2</c> when unknown.</summary>
        private static string EraNameFor(GameContent content, CityState city)
        {
            string fallback = content.TryGetEra(city.Era, out EraDefinition? era)
                ? era.Name
                : Loc.Format("conn.status.era_fallback", city.Era.ToString(CultureInfo.InvariantCulture));
            return Loc.Content("era", city.Era.ToString(CultureInfo.InvariantCulture), fallback);
        }

        /// <summary>The connection state in one word for the indicator.</summary>
        private static string ConnectionTextFor(ConnectionState connection)
        {
            switch (connection)
            {
                case ConnectionState.Connecting:
                    return Loc.Get("hud.conn.connecting");
                case ConnectionState.Connected:
                    return Loc.Get("hud.conn.online");
                case ConnectionState.Offline:
                    return Loc.Get("hud.conn.offline");
                case ConnectionState.Unauthorized:
                    return Loc.Get("hud.conn.unauthorized");
                case ConnectionState.IncompatibleVersion:
                    return Loc.Get("hud.conn.incompatible");
                default:
                    return Loc.Get("hud.conn.server_error");
            }
        }

        /// <summary>Connected is ok, connecting is pending, everything else is a problem.</summary>
        private static ConnectionLevel ConnectionLevelFor(ConnectionState connection)
        {
            switch (connection)
            {
                case ConnectionState.Connected:
                    return ConnectionLevel.Ok;
                case ConnectionState.Connecting:
                    return ConnectionLevel.Pending;
                default:
                    return ConnectionLevel.Problem;
            }
        }

        /// <summary><c>part / whole</c> with plain digits.</summary>
        private static string Fraction(long part, long whole)
        {
            return part.ToString(CultureInfo.InvariantCulture) + " / " + whole.ToString(CultureInfo.InvariantCulture);
        }
    }
}
