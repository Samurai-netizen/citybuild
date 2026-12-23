#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Connection;
using CityBuilder.Client.Presentation.Localization;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Connection
{
    /// <summary>The words and flags of the connection banner and the blocking screen, for every connection state (M0-55).</summary>
    public sealed class ConnectionBannerModelTests
    {
        /// <summary>A connected client, and one that is still connecting, show nothing: the city is current or on its way.</summary>
        [TestCase(ConnectionState.Connected)]
        [TestCase(ConnectionState.Connecting)]
        public void Create_ConnectedOrConnecting_ShowsNothing(ConnectionState state)
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(state, 600, false);

            Assert.That(model.IsAnythingShown, Is.False);
            Assert.That(model.IsBannerShown, Is.False);
            Assert.That(model.IsBlocking, Is.False);
            Assert.That(model.Message, Is.Empty);
            Assert.That(model.SyncedText, Is.Empty);
            Assert.That(model.ActionText, Is.Empty);
        }

        /// <summary>Offline shows the banner with the age of the last sync and "Reconnect".</summary>
        [Test]
        public void Create_Offline_ShowsTheBannerWithTheSyncAgeAndReconnect()
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(ConnectionState.Offline, 200, false);

            Assert.That(model.IsBannerShown, Is.True);
            Assert.That(model.IsBlocking, Is.False);
            Assert.That(model.Message, Is.EqualTo(ConnectionBannerModel.OfflineMessage));
            Assert.That(model.SyncedText, Is.EqualTo("Last synced 3m ago"));
            Assert.That(model.ActionText, Is.EqualTo("Reconnect"));
            Assert.That(model.ActionEnabled, Is.True);
        }

        /// <summary>The wordmark text stays Cyrillic and Reconnect follows the active language.</summary>
        [TestCase(Language.En, "Reconnect")]
        [TestCase(Language.Ru, "Переподключиться")]
        public void LoadingAndReconnect_UseTheGameTitleAndLocalizedAction(Language language, string action)
        {
            Language previousLanguage = Loc.CurrentLanguage;
            try
            {
                Loc.ResetToResources(language);
                var model = ConnectionBannerModel.Create(ConnectionState.Offline, 30, false);

                Assert.That(Loc.Get("conn.screen.title"), Is.EqualTo("Погост"));
                Assert.That(model.ActionText, Is.EqualTo(action));
            }
            finally
            {
                Loc.ResetToResources(previousLanguage);
            }
        }

        /// <summary>A server fault shows the banner with its own line and the same action.</summary>
        [Test]
        public void Create_ServerError_ShowsTheBannerWithItsOwnLine()
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(ConnectionState.ServerError, 12, false);

            Assert.That(model.IsBannerShown, Is.True);
            Assert.That(model.Message, Is.EqualTo(ConnectionBannerModel.ServerErrorMessage));
            Assert.That(model.SyncedText, Is.EqualTo("Last synced 12s ago"));
            Assert.That(model.ActionText, Is.EqualTo("Reconnect"));
        }

        /// <summary>A refused login shows the banner with "Sign in again": the re-login flow.</summary>
        [Test]
        public void Create_Unauthorized_OffersSignInAgain()
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(ConnectionState.Unauthorized, 3600, false);

            Assert.That(model.IsBannerShown, Is.True);
            Assert.That(model.IsBlocking, Is.False);
            Assert.That(model.Message, Is.EqualTo(ConnectionBannerModel.UnauthorizedMessage));
            Assert.That(model.SyncedText, Is.EqualTo("Last synced 1h ago"));
            Assert.That(model.ActionText, Is.EqualTo("Sign in again"));
        }

        /// <summary>An incompatible version blocks: no banner, a title and a message that tell the player what to do, and "Check again".</summary>
        [Test]
        public void Create_IncompatibleVersion_BlocksWithAClearMessage()
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(ConnectionState.IncompatibleVersion, 30, false);

            Assert.That(model.IsBlocking, Is.True);
            Assert.That(model.IsBannerShown, Is.False);
            Assert.That(model.BlockingTitleText, Is.EqualTo("Update needed"));
            Assert.That(model.BlockingMessageText, Does.Contain("does not match the server"));
            Assert.That(model.BlockingMessageText, Does.Contain("Install the latest version"));
            Assert.That(model.ActionText, Is.EqualTo("Check again"));
            Assert.That(model.ActionEnabled, Is.True);
        }

        /// <summary>While a retry runs the button says so and is off, in the banner and on the blocking screen alike.</summary>
        [TestCase(ConnectionState.Offline)]
        [TestCase(ConnectionState.ServerError)]
        [TestCase(ConnectionState.Unauthorized)]
        [TestCase(ConnectionState.IncompatibleVersion)]
        public void Create_WhileRetrying_TheActionIsOff(ConnectionState state)
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(state, 30, true);

            Assert.That(model.ActionText, Is.EqualTo("Trying…"));
            Assert.That(model.ActionEnabled, Is.False);
        }

        /// <summary>Only the three states with a banner and the blocking state show anything; every state of the enum is accounted for.</summary>
        [Test]
        public void Create_EveryState_ShowsOneOfNothingBannerOrBlocking()
        {
            foreach (ConnectionState state in Enum.GetValues(typeof(ConnectionState)))
            {
                ConnectionBannerModel model = ConnectionBannerModel.Create(state, 100, false);

                Assert.That(model.IsBannerShown && model.IsBlocking, Is.False, state.ToString());
                bool shown = state != ConnectionState.Connected && state != ConnectionState.Connecting;
                Assert.That(model.IsAnythingShown, Is.EqualTo(shown), state.ToString());
            }
        }

        /// <summary>A negative age (a clock that went back) reads as just now.</summary>
        [Test]
        public void Create_NegativeAge_IsJustNow()
        {
            Assert.That(ConnectionBannerModel.Create(ConnectionState.Offline, -5, false).SyncedText, Is.EqualTo("Last synced just now"));
        }

        /// <summary>Two models of the same inputs are equal, and a change of the age's unit makes them differ, so the screen redraws only then.</summary>
        [Test]
        public void Equals_SameInputs_AreEqual_AndADifferentAgeIsNot()
        {
            ConnectionBannerModel a = ConnectionBannerModel.Create(ConnectionState.Offline, 61, false);
            ConnectionBannerModel same = ConnectionBannerModel.Create(ConnectionState.Offline, 90, false);
            ConnectionBannerModel later = ConnectionBannerModel.Create(ConnectionState.Offline, 120, false);

            Assert.That(a, Is.EqualTo(same));
            Assert.That(a, Is.Not.EqualTo(later));
            Assert.That(a, Is.Not.EqualTo(ConnectionBannerModel.Create(ConnectionState.ServerError, 61, false)));
        }

        /// <summary>An outdated client shows the blocking screen with a store button when a store URL is configured, localized in Russian (M1-14).</summary>
        [Test]
        public void IncompatibleVersion_WithStoreUrl_ShowsStoreButton_AndRussianText()
        {
            CityBuilder.Client.Presentation.Localization.Loc.SetLanguage(CityBuilder.Client.Presentation.Localization.Language.Ru);
            try
            {
                ConnectionBannerModel withStore = ConnectionBannerModel.Create(
                    ConnectionState.IncompatibleVersion,
                    0,
                    false,
                    storeUrl: "https://www.rustore.ru/catalog/app/com.pogost.citybuilder");
                ConnectionBannerModel withoutStore = ConnectionBannerModel.Create(
                    ConnectionState.IncompatibleVersion,
                    0,
                    false,
                    storeUrl: string.Empty);

                Assert.That(withStore.IsBlocking, Is.True);
                Assert.That(withStore.BlockingTitleText, Is.EqualTo("Нужно обновление"));
                Assert.That(withStore.HasStoreButton, Is.True);
                Assert.That(withStore.StoreButtonText, Is.EqualTo("Открыть магазин"));
                Assert.That(withoutStore.HasStoreButton, Is.False);
            }
            finally
            {
                CityBuilder.Client.Presentation.Localization.Loc.SetLanguage(CityBuilder.Client.Presentation.Localization.Language.En);
            }
        }

        /// <summary>A server update in progress (502/503) shows the maintenance banner instead of a generic server fault (M1-14).</summary>
        [Test]
        public void ServerError_DuringMaintenance_ShowsMaintenanceMessage()
        {
            ConnectionBannerModel model = ConnectionBannerModel.Create(ConnectionState.ServerError, 30, false, isMaintenance: true);

            Assert.That(model.IsBannerShown, Is.True);
            Assert.That(model.Message, Does.Contain("update in progress").IgnoreCase);
            Assert.That(model.ActionText, Is.EqualTo("Reconnect"));
        }

        /// <summary>Startup failures map to a retryable banner for offline/maintenance and a store-linked blocker for 426 (M1-14).</summary>
        [Test]
        public void ForStartupFailure_HandlesOfflineMaintenanceAndUpdateRequired()
        {
            var offline = new CityBuilder.Client.Net.ApiError(CityBuilder.Client.Net.ApiErrorCodes.ClientNetworkError, 0, "offline", null, null, null);
            var maintenance = new CityBuilder.Client.Net.ApiError(CityBuilder.Client.Net.ApiErrorCodes.ClientInvalidResponse, 503, "503", null, null, null);
            var outdated = new CityBuilder.Client.Net.ApiError(CityBuilder.Client.Net.ApiErrorCodes.UnsupportedClientVersion, 426, "old", null, null, null);

            ConnectionBannerModel offlineModel = ConnectionBannerModel.ForStartupFailure(offline, false);
            ConnectionBannerModel maintModel = ConnectionBannerModel.ForStartupFailure(maintenance, false);
            ConnectionBannerModel outdatedModel = ConnectionBannerModel.ForStartupFailure(outdated, false, "https://www.rustore.ru/catalog/app/com.pogost.citybuilder");

            Assert.That(offlineModel.IsBannerShown, Is.True);
            Assert.That(offlineModel.ActionEnabled, Is.True);
            Assert.That(maintModel.IsBannerShown, Is.True);
            Assert.That(maintModel.Message, Does.Contain("update in progress").IgnoreCase);
            Assert.That(outdatedModel.IsBlocking, Is.True);
            Assert.That(outdatedModel.HasStoreButton, Is.True);
        }
    }
}
