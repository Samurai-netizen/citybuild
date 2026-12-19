#nullable enable

using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Bootstrap
{
    /// <summary>
    /// What the start screen says: a one-line headline for the status label and, for a fatal error, the lines under it (localized in M1-07).
    /// </summary>
    public sealed class ConnectionStatusModel
    {
        /// <summary>The most content errors listed on the fatal screen; the rest are counted.</summary>
        private const int MaxListedErrors = 8;

        /// <summary>The content id of the coins item.</summary>
        public const string CoinsItemId = "coins";

        /// <summary>Creates a model; use the static members.</summary>
        private ConnectionStatusModel(string headline, IReadOnlyList<string> details, bool isFatal)
        {
            Headline = headline;
            Details = details;
            IsFatal = isFatal;
        }

        /// <summary>The label text.</summary>
        public string Headline { get; }

        /// <summary>Lines shown under the headline of a fatal screen; empty otherwise.</summary>
        public IReadOnlyList<string> Details { get; }

        /// <summary>Whether the fatal error screen is shown instead of the status label.</summary>
        public bool IsFatal { get; }

        /// <summary>Shown from the start until the flow ends.</summary>
        public static ConnectionStatusModel Connecting()
        {
            return new ConnectionStatusModel(Loc.Get("conn.status.connecting"), new string[0], false);
        }

        /// <summary>The client could not be built from its settings asset: a configuration error, fatal.</summary>
        public static ConnectionStatusModel BadSettings(string reason)
        {
            return new ConnectionStatusModel(
                Loc.Get("conn.status.cannot_start"),
                new[] { Loc.Format("conn.status.bad_settings", reason) },
                true);
        }

        /// <summary>The status for how the flow ended.</summary>
        public static ConnectionStatusModel From(StartupOutcome outcome)
        {
            switch (outcome.Kind)
            {
                case StartupResultKind.Connected:
                    return new ConnectionStatusModel(ConnectedText(outcome.Content!, outcome.City!), new string[0], false);
                case StartupResultKind.InvalidContent:
                    return new ConnectionStatusModel(Loc.Get("conn.status.invalid_content"), ContentErrorLines(outcome.ContentErrors), true);
                default:
                    return new ConnectionStatusModel(FailedText(outcome.Error!), new string[0], false);
            }
        }

        /// <summary>The status for the connection as the polling sees it (M0-41).</summary>
        public static ConnectionStatusModel ForConnection(ConnectionState state, ApiError? error, GameContent content, CitySnapshot? snapshot)
        {
            string code = error == null ? string.Empty : " (" + error.Code + ")";
            switch (state)
            {
                case ConnectionState.Connecting:
                    return Connecting();
                case ConnectionState.Connected:
                    CityState? city = snapshot?.CopyCity();
                    int era = city == null ? 0 : city.Era;
                    long coins = city == null ? 0 : city.Purse;
                    return new ConnectionStatusModel(ConnectedText(content, era, coins), new string[0], false);
                case ConnectionState.Offline:
                    string reason = error != null && error.Code == ApiErrorCodes.ClientTimeout
                        ? Loc.Get("conn.status.reason_timeout")
                        : Loc.Get("conn.status.reason_unreachable");
                    return new ConnectionStatusModel(Loc.Format("conn.status.offline", reason, code), new string[0], false);
                case ConnectionState.Unauthorized:
                    return new ConnectionStatusModel(Loc.Format("conn.status.unauthorized", code), new string[0], false);
                case ConnectionState.IncompatibleVersion:
                    string detail = error == null ? Loc.Get("conn.status.other_content_version") : code;
                    return new ConnectionStatusModel(Loc.Format("conn.status.incompatible", detail), new string[0], false);
                default:
                    return new ConnectionStatusModel(Loc.Format("conn.status.server_problem", code), new string[0], false);
            }
        }

        /// <summary><c>Connected - Early Middle Ages - Coins: 700</c> from the first answer's DTO.</summary>
        private static string ConnectedText(GameContent content, CitySnapshotDto city)
        {
            return ConnectedText(content, city.City.Era, city.City.Purse);
        }

        /// <summary><c>Connected - Early Middle Ages - Coins: 700</c> using localized era and item names.</summary>
        private static string ConnectedText(GameContent content, int eraNumber, long coinsAmount)
        {
            string fallbackEra = content.TryGetEra(eraNumber, out EraDefinition? eraDefinition)
                ? eraDefinition.Name
                : Loc.Format("conn.status.era_fallback", eraNumber.ToString(CultureInfo.InvariantCulture));
            string era = Loc.Content("era", eraNumber.ToString(CultureInfo.InvariantCulture), fallbackEra);
            string coinsName = Loc.ItemName(content, new ItemId(CoinsItemId));
            return Loc.Format("conn.status.connected", era, coinsName, coinsAmount.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>A sentence for a failed request; the code is added so a bug report names it.</summary>
        private static string FailedText(ApiError error)
        {
            string text;
            switch (error.Code)
            {
                case ApiErrorCodes.ClientNetworkError:
                    text = Loc.Get("conn.status.fail_network");
                    break;
                case ApiErrorCodes.ClientTimeout:
                    text = Loc.Get("conn.status.fail_timeout");
                    break;
                case ApiErrorCodes.ClientInvalidResponse:
                    text = Loc.Get("conn.status.fail_invalid_response");
                    break;
                case ApiErrorCodes.NotFound:
                    text = Loc.Get("conn.status.fail_no_dev_login");
                    break;
                case ApiErrorCodes.InvalidArgument:
                    text = Loc.Get("conn.status.fail_bad_dev_name");
                    break;
                case ApiErrorCodes.RateLimited:
                    text = Loc.Get("conn.status.fail_rate_limited");
                    break;
                default:
                    text = Loc.Get("conn.status.fail_generic");
                    break;
            }

            return Loc.Format("conn.status.not_connected", text, error.Code);
        }

        /// <summary>One line per content error (at most <see cref="MaxListedErrors"/>), then a count of the rest.</summary>
        private static IReadOnlyList<string> ContentErrorLines(IReadOnlyList<ContentError> errors)
        {
            var lines = new List<string>();
            for (int i = 0; i < errors.Count && i < MaxListedErrors; i++)
            {
                lines.Add(errors[i].Path + ": " + errors[i].Message);
            }

            if (errors.Count > MaxListedErrors)
            {
                lines.Add(Loc.Format("conn.status.more_errors", (errors.Count - MaxListedErrors).ToString(CultureInfo.InvariantCulture)));
            }

            return lines;
        }
    }
}
