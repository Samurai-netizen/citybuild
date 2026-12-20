#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>Body of <c>POST /api/v1/auth/guest</c> (M1-12): the client-generated install secret only.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class GuestAuthRequestDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public GuestAuthRequestDto(string installSecret)
        {
            InstallSecret = installSecret;
        }

        /// <summary>The client-generated URL-safe ASCII install secret (32 to 128 chars).</summary>
        public string InstallSecret { get; }
    }

    /// <summary>Body of <c>POST /api/v1/auth/refresh</c> (M1-12): the opaque refresh token only.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RefreshTokenRequestDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public RefreshTokenRequestDto(string refreshToken)
        {
            RefreshToken = refreshToken;
        }

        /// <summary>The refresh token previously issued by guest login or refresh.</summary>
        public string RefreshToken { get; }
    }

    /// <summary>Answer of <c>POST /api/v1/auth/guest</c>, <c>POST /api/v1/auth/refresh</c>, and <c>POST /api/v1/auth/recover</c> (M1-12).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class GuestAuthResponseDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public GuestAuthResponseDto(
            string accessToken,
            DateTimeOffset expiresAtUtc,
            string refreshToken,
            DateTimeOffset refreshExpiresAtUtc)
        {
            AccessToken = accessToken;
            ExpiresAtUtc = expiresAtUtc;
            RefreshToken = refreshToken;
            RefreshExpiresAtUtc = refreshExpiresAtUtc;
        }

        /// <summary>The signed bearer JWT.</summary>
        public string AccessToken { get; }

        /// <summary>When the access token expires (UTC).</summary>
        public DateTimeOffset ExpiresAtUtc { get; }

        /// <summary>The opaque sliding refresh token.</summary>
        public string RefreshToken { get; }

        /// <summary>When the refresh token expires (UTC).</summary>
        public DateTimeOffset RefreshExpiresAtUtc { get; }
    }

    /// <summary>Answer of <c>POST /api/v1/account/recovery-code</c> (M1-12 Part B): shown once to the player.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RecoveryCodeResponseDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public RecoveryCodeResponseDto(string recoveryCode)
        {
            RecoveryCode = recoveryCode;
        }

        /// <summary>The formatted single-use recovery code (<c>XXXX-XXXX-XXXX-XXXX</c>).</summary>
        public string RecoveryCode { get; }
    }

    /// <summary>Body of <c>POST /api/v1/auth/recover</c> (M1-12 Part B): the recovery code and new install secret.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class RecoverAccountRequestDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public RecoverAccountRequestDto(string recoveryCode, string newInstallSecret)
        {
            RecoveryCode = recoveryCode;
            NewInstallSecret = newInstallSecret;
        }

        /// <summary>The single-use recovery code entered by the player.</summary>
        public string RecoveryCode { get; }

        /// <summary>The new install's generated secret.</summary>
        public string NewInstallSecret { get; }
    }

    /// <summary>Body of <c>POST /api/v1/account/delete</c> (M1-12 Part B): explicit confirmation flag.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class DeleteAccountRequestDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public DeleteAccountRequestDto(bool confirm)
        {
            Confirm = confirm;
        }

        /// <summary>Must be true to confirm deletion.</summary>
        public bool Confirm { get; }
    }

    /// <summary>Answer of <c>POST /api/v1/account/delete</c> (M1-12 Part B).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class DeleteAccountResponseDto
    {
        /// <summary>Creates the DTO.</summary>
        [JsonConstructor]
        public DeleteAccountResponseDto(DateTimeOffset deletionRequestedAtUtc, DateTimeOffset purgeAfterUtc)
        {
            DeletionRequestedAtUtc = deletionRequestedAtUtc;
            PurgeAfterUtc = purgeAfterUtc;
        }

        /// <summary>When deletion was recorded (UTC).</summary>
        public DateTimeOffset DeletionRequestedAtUtc { get; }

        /// <summary>When the privacy grace period ends and permanent purge may run (UTC).</summary>
        public DateTimeOffset PurgeAfterUtc { get; }
    }
}
