#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Connection
{
    /// <summary>
    /// What the connection banner and the blocking screen say (M0-55, localized in M1-07), as plain text and flags.
    /// </summary>
    public sealed class ConnectionBannerModel : IEquatable<ConnectionBannerModel>
    {
        /// <summary>The banner's line while the server cannot be reached.</summary>
        public static string OfflineMessage => Loc.Get("conn.banner.offline");

        /// <summary>The banner's line while the server answers with a fault of its own.</summary>
        public static string ServerErrorMessage => Loc.Get("conn.banner.server_error");

        /// <summary>The banner's line while a server update or restart is in progress (HTTP 502/503/504, M1-14).</summary>
        public static string MaintenanceMessage => Loc.Get("conn.banner.maintenance");

        /// <summary>The store button's text on the update-required blocking screen (M1-14).</summary>
        public static string OpenStoreText => Loc.Get("conn.banner.open_store");

        /// <summary>The banner's line while the server does not accept the login.</summary>
        public static string UnauthorizedMessage => Loc.Get("conn.banner.unauthorized");

        /// <summary>The title of the blocking screen.</summary>
        public static string BlockingTitle => Loc.Get("conn.banner.blocking_title");

        /// <summary>The message of the blocking screen: what is wrong and what the player can do.</summary>
        public static string BlockingMessage => Loc.Get("conn.banner.blocking_message");

        /// <summary>The action while the server is down or faulty.</summary>
        public static string ReconnectText => Loc.Get("conn.screen.reconnect");

        /// <summary>The action while the login is refused.</summary>
        public static string SignInAgainText => Loc.Get("conn.banner.sign_in_again");

        /// <summary>The action of the blocking screen.</summary>
        public static string CheckAgainText => Loc.Get("conn.banner.check_again");

        /// <summary>The action's text while a retry is running; the button is off then.</summary>
        public static string TryingText => Loc.Get("conn.banner.trying");

        /// <summary>Creates a model; use <see cref="Create"/>.</summary>
        private ConnectionBannerModel()
        {
        }

        /// <summary>Whether the illustrated startup or reconnect screen is shown.</summary>
        public bool IsBannerShown { get; private set; }

        /// <summary>The completed work steps during startup, or null outside startup.</summary>
        public int? StartupStepsCompleted { get; private set; }

        /// <summary>Whether the recovery action is waiting on the connection monitor.</summary>
        public bool IsReconnecting { get; private set; }

        /// <summary>Whether the blocking screen is shown: nothing the client has is usable with this server.</summary>
        public bool IsBlocking { get; private set; }

        /// <summary>The banner's line, or empty when the banner is not shown.</summary>
        public string Message { get; private set; } = string.Empty;

        /// <summary>When the city shown was last synced, such as <c>Last synced 3m ago</c>; empty when the banner is not shown.</summary>
        public string SyncedText { get; private set; } = string.Empty;

        /// <summary>The action's button text; empty when nothing is shown.</summary>
        public string ActionText { get; private set; } = string.Empty;

        /// <summary>Whether the action's button works: false while a retry is running.</summary>
        public bool ActionEnabled { get; private set; }

        /// <summary>The blocking screen's title, or empty when it is not shown.</summary>
        public string BlockingTitleText { get; private set; } = string.Empty;

        /// <summary>The blocking screen's message, or empty when it is not shown.</summary>
        public string BlockingMessageText { get; private set; } = string.Empty;

        /// <summary>Whether the blocking screen shows a button to open the app store page (M1-14).</summary>
        public bool HasStoreButton { get; private set; }

        /// <summary>The store button's text when <see cref="HasStoreButton"/> is true.</summary>
        public string StoreButtonText { get; private set; } = string.Empty;

        /// <summary>Whether anything is shown.</summary>
        public bool IsAnythingShown => IsBannerShown || IsBlocking;

        /// <summary>Shows the illustrated screen while the client loads for the first time or retries startup.</summary>
        public static ConnectionBannerModel Loading(int completedSteps, bool isRetrying = false)
        {
            return new ConnectionBannerModel
            {
                IsBannerShown = true,
                StartupStepsCompleted = completedSteps,
                Message = Loc.Get(isRetrying ? "conn.screen.reconnecting" : "conn.screen.loading"),
                ActionText = isRetrying ? TryingText : string.Empty,
            };
        }

        /// <summary>Makes the words for how the connection stands.</summary>
        public static ConnectionBannerModel Create(
            ConnectionState state,
            long secondsSinceSync,
            bool isRetrying,
            bool isMaintenance = false,
            string? storeUrl = null)
        {
            var model = new ConnectionBannerModel();
            switch (state)
            {
                case ConnectionState.Offline:
                    model.ShowBanner(OfflineMessage, ReconnectText, secondsSinceSync, isRetrying);
                    break;
                case ConnectionState.ServerError:
                    model.ShowBanner(isMaintenance ? MaintenanceMessage : ServerErrorMessage, ReconnectText, secondsSinceSync, isRetrying);
                    break;
                case ConnectionState.Unauthorized:
                    model.ShowBanner(UnauthorizedMessage, SignInAgainText, secondsSinceSync, isRetrying);
                    break;
                case ConnectionState.IncompatibleVersion:
                    model.IsBlocking = true;
                    model.BlockingTitleText = BlockingTitle;
                    model.BlockingMessageText = BlockingMessage;
                    model.ActionText = isRetrying ? TryingText : CheckAgainText;
                    model.ActionEnabled = !isRetrying;
                    model.HasStoreButton = !string.IsNullOrWhiteSpace(storeUrl);
                    model.StoreButtonText = model.HasStoreButton ? OpenStoreText : string.Empty;
                    break;
            }

            return model;
        }

        /// <summary>Whether <paramref name="error"/> indicates a transient server deployment or gateway restart (502, 503, 504).</summary>
        public static bool IsMaintenanceError(CityBuilder.Client.Net.ApiError? error)
        {
            return error != null && (error.Status == 502 || error.Status == 503 || error.Status == 504);
        }

        /// <summary>Builds a retryable banner or blocking update screen for a failed startup attempt (M1-14 part C).</summary>
        /// <param name="error">The API error returned during startup.</param>
        /// <param name="isRetrying">Whether a retry is currently in flight.</param>
        /// <param name="storeUrl">Optional store page URL for the M0-58 update gate.</param>
        /// <returns>The banner or blocker model.</returns>
        public static ConnectionBannerModel ForStartupFailure(CityBuilder.Client.Net.ApiError error, bool isRetrying, string? storeUrl = null)
        {
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            if (error.Code == CityBuilder.Client.Net.ApiErrorCodes.UnsupportedClientVersion)
            {
                return Create(ConnectionState.IncompatibleVersion, 0, isRetrying, false, storeUrl);
            }

            ConnectionState state = error.Code == CityBuilder.Client.Net.ApiErrorCodes.ClientNetworkError
                || error.Code == CityBuilder.Client.Net.ApiErrorCodes.ClientTimeout
                ? ConnectionState.Offline
                : ConnectionState.ServerError;
            ConnectionBannerModel model = Create(state, 0, isRetrying, IsMaintenanceError(error), storeUrl);
            model.SyncedText = string.Empty;
            return model;
        }

        /// <summary>True when every text and flag is the same: the screen has nothing to redraw.</summary>
        public bool Equals(ConnectionBannerModel? other)
        {
            return other != null
                && IsBannerShown == other.IsBannerShown
                && IsBlocking == other.IsBlocking
                && StartupStepsCompleted == other.StartupStepsCompleted
                && IsReconnecting == other.IsReconnecting
                && Message == other.Message
                && SyncedText == other.SyncedText
                && ActionText == other.ActionText
                && ActionEnabled == other.ActionEnabled
                && BlockingTitleText == other.BlockingTitleText
                && BlockingMessageText == other.BlockingMessageText
                && HasStoreButton == other.HasStoreButton
                && StoreButtonText == other.StoreButtonText;
        }

        /// <summary>See <see cref="Equals(ConnectionBannerModel?)"/>.</summary>
        public override bool Equals(object? obj) => Equals(obj as ConnectionBannerModel);

        /// <summary>A hash of the texts that change most, which goes with <see cref="Equals(ConnectionBannerModel?)"/>.</summary>
        public override int GetHashCode() => HashCode.Combine(IsBannerShown, IsBlocking, Message, SyncedText, ActionText);

        /// <summary>Fills the banner's members.</summary>
        private void ShowBanner(string message, string action, long secondsSinceSync, bool isRetrying)
        {
            IsBannerShown = true;
            IsReconnecting = isRetrying;
            Message = isRetrying ? Loc.Get("conn.screen.reconnecting") : message;
            SyncedText = Loc.Format("conn.banner.last_synced", SyncAgeText.Format(Math.Max(0, secondsSinceSync)));
            ActionText = isRetrying ? TryingText : action;
            ActionEnabled = !isRetrying;
        }
    }
}
