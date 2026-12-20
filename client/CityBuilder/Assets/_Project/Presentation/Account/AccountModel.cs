#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Account
{
    /// <summary>
    /// Pure-C# view-model for the Account section in Settings (M1-12 Part C): generating a one-time recovery code, restoring a town on a
    /// fresh install, and deleting the account with an explicit typed confirmation word (<c>УДАЛИТЬ</c> in Russian, <c>DELETE</c> in English).
    /// </summary>
    public sealed class AccountModel
    {
        /// <summary>Typed confirmation word required in Russian.</summary>
        public const string RussianDeleteWord = "УДАЛИТЬ";

        /// <summary>Typed confirmation word required in English.</summary>
        public const string EnglishDeleteWord = "DELETE";

        /// <summary>The guest auth service that talks to the server.</summary>
        private readonly GuestAuthService _auth;

        /// <summary>Creates the account view-model.</summary>
        /// <param name="auth">The guest auth service.</param>
        public AccountModel(GuestAuthService auth)
        {
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        }

        /// <summary>Raised whenever any displayed property changes.</summary>
        public event Action? Changed;

        /// <summary>Raised after a town is successfully restored on this install so bootstrap can reload the city.</summary>
        public event Action? TownRestored;

        /// <summary>Raised after account deletion is accepted by the server so bootstrap can return to a clean state.</summary>
        public event Action? AccountDeleted;

        /// <summary>Whether an account request is currently in flight.</summary>
        public bool IsBusy { get; private set; }

        /// <summary>The one-time recovery code shown after generation, or null when not yet generated or dismissed.</summary>
        public string? CurrentRecoveryCode { get; private set; }

        /// <summary>The last error message, or null when no error is active.</summary>
        public string? LastErrorMessage { get; private set; }

        /// <summary>When the account will be permanently purged after deletion was requested, or null.</summary>
        public DateTimeOffset? DeletionPurgeAfterUtc { get; private set; }

        /// <summary>Returns the exact typed confirmation word required for <paramref name="language"/>.</summary>
        /// <param name="language">The active UI language.</param>
        /// <returns><see cref="RussianDeleteWord"/> for Russian, <see cref="EnglishDeleteWord"/> for English.</returns>
        public static string RequiredDeleteWord(Language language)
        {
            return language == Language.Ru ? RussianDeleteWord : EnglishDeleteWord;
        }

        /// <summary>Whether <paramref name="typedInput"/> matches the required confirmation word for <paramref name="language"/>.</summary>
        /// <param name="typedInput">The text typed by the player.</param>
        /// <param name="language">The active UI language.</param>
        /// <returns>True when deletion may proceed.</returns>
        public static bool CanConfirmDelete(string? typedInput, Language language)
        {
            if (string.IsNullOrWhiteSpace(typedInput))
            {
                return false;
            }

            string trimmed = typedInput.Trim();
            return string.Equals(trimmed, RequiredDeleteWord(language), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Requests a new one-time recovery code from the server and exposes it in <see cref="CurrentRecoveryCode"/>.</summary>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>True on success.</returns>
        public async Task<bool> GenerateRecoveryCodeAsync(CancellationToken cancellationToken)
        {
            if (IsBusy)
            {
                return false;
            }

            IsBusy = true;
            LastErrorMessage = null;
            Changed?.Invoke();

            try
            {
                ApiResult<RecoveryCodeResponseDto> result = await _auth.IssueRecoveryCodeAsync(cancellationToken);
                if (!result.IsSuccess)
                {
                    LastErrorMessage = result.Error!.Detail ?? result.Error.Code;
                    return false;
                }

                CurrentRecoveryCode = result.Value!.RecoveryCode;
                return true;
            }
            finally
            {
                IsBusy = false;
                Changed?.Invoke();
            }
        }

        /// <summary>Clears the displayed one-time recovery code from memory once the player dismisses it.</summary>
        public void ClearDisplayedRecoveryCode()
        {
            CurrentRecoveryCode = null;
            Changed?.Invoke();
        }

        /// <summary>Restores a town on this install using <paramref name="recoveryCode"/>.</summary>
        /// <param name="recoveryCode">The recovery code entered by the player.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>True on success.</returns>
        public async Task<bool> RestoreTownAsync(string? recoveryCode, CancellationToken cancellationToken)
        {
            if (IsBusy || string.IsNullOrWhiteSpace(recoveryCode))
            {
                LastErrorMessage = "INVALID_ARGUMENT";
                Changed?.Invoke();
                return false;
            }

            IsBusy = true;
            LastErrorMessage = null;
            Changed?.Invoke();

            try
            {
                ApiResult<GuestAuthResponseDto> result = await _auth.RecoverAsync(recoveryCode.Trim(), cancellationToken);
                if (!result.IsSuccess)
                {
                    LastErrorMessage = result.Error!.Detail ?? result.Error.Code;
                    return false;
                }

                CurrentRecoveryCode = null;
                TownRestored?.Invoke();
                return true;
            }
            finally
            {
                IsBusy = false;
                Changed?.Invoke();
            }
        }

        /// <summary>Deletes the account only if <paramref name="typedConfirmation"/> matches <see cref="RequiredDeleteWord"/>.</summary>
        /// <param name="typedConfirmation">The text typed by the player.</param>
        /// <param name="language">The active UI language.</param>
        /// <param name="cancellationToken">Cancels the request.</param>
        /// <returns>True when the server accepted deletion.</returns>
        public async Task<bool> DeleteAccountAsync(string? typedConfirmation, Language language, CancellationToken cancellationToken)
        {
            if (IsBusy || !CanConfirmDelete(typedConfirmation, language))
            {
                LastErrorMessage = "CONFIRMATION_REQUIRED";
                Changed?.Invoke();
                return false;
            }

            IsBusy = true;
            LastErrorMessage = null;
            Changed?.Invoke();

            try
            {
                ApiResult<DeleteAccountResponseDto> result = await _auth.DeleteAccountAsync(cancellationToken);
                if (!result.IsSuccess)
                {
                    LastErrorMessage = result.Error!.Detail ?? result.Error.Code;
                    return false;
                }

                CurrentRecoveryCode = null;
                DeletionPurgeAfterUtc = result.Value!.PurgeAfterUtc;
                AccountDeleted?.Invoke();
                return true;
            }
            finally
            {
                IsBusy = false;
                Changed?.Invoke();
            }
        }
    }
}
