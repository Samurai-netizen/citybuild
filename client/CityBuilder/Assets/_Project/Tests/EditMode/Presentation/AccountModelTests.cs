#nullable enable

using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Account;
using CityBuilder.Client.Presentation.Localization;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// EditMode tests for <see cref="AccountModel"/> (M1-12 Part C): typed delete confirmation in Russian and English, and refusing delete
    /// when the confirmation word does not match.
    /// </summary>
    public sealed class AccountModelTests
    {
        /// <summary>Delete confirmation requires the exact localized word (<c>УДАЛИТЬ</c> in Russian, <c>DELETE</c> in English).</summary>
        [Test]
        public void CanConfirmDelete_MatchesLocalizedWordOnly()
        {
            Assert.That(AccountModel.CanConfirmDelete("УДАЛИТЬ", Language.Ru), Is.True);
            Assert.That(AccountModel.CanConfirmDelete("  удалить  ", Language.Ru), Is.True);
            Assert.That(AccountModel.CanConfirmDelete("DELETE", Language.Ru), Is.False);
            Assert.That(AccountModel.CanConfirmDelete("DELETE", Language.En), Is.True);
            Assert.That(AccountModel.CanConfirmDelete("delete", Language.En), Is.True);
            Assert.That(AccountModel.CanConfirmDelete("", Language.En), Is.False);
        }

        /// <summary>Calling <see cref="AccountModel.DeleteAccountAsync"/> with the wrong confirmation word refuses without calling the API.</summary>
        [Test]
        public async Task DeleteAccountAsync_WrongTypedWord_RefusesLocally()
        {
            var transport = new ThrowingTransport();
            var api = new ApiClient("https://example.test", 10, transport);
            var auth = new GuestAuthService(api, new EmptyStore());
            var model = new AccountModel(auth);

            bool deleted = await model.DeleteAccountAsync("WRONG", Language.En, CancellationToken.None);

            Assert.That(deleted, Is.False);
            Assert.That(model.LastErrorMessage, Is.EqualTo("CONFIRMATION_REQUIRED"));
        }

        /// <summary>Transport that fails the test if called.</summary>
        private sealed class ThrowingTransport : IApiTransport
        {
            /// <inheritdoc />
            public Task<ApiTransportResponse> SendAsync(ApiTransportRequest request, CancellationToken cancellationToken)
            {
                Assert.Fail("Transport should not be called when typed confirmation does not match.");
                return Task.FromResult(new ApiTransportResponse(500, string.Empty, null, null));
            }
        }

        /// <summary>Empty credential store.</summary>
        private sealed class EmptyStore : IGuestCredentialStore
        {
            /// <inheritdoc />
            public StoredGuestCredentials? Load() => null;

            /// <inheritdoc />
            public void Save(StoredGuestCredentials credentials) { }

            /// <inheritdoc />
            public void Clear() { }
        }
    }
}
