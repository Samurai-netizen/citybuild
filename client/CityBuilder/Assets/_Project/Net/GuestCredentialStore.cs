#nullable enable

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace CityBuilder.Client.Net
{
    /// <summary>Persisted guest install secret and sliding refresh token (M1-12 Part C).</summary>
    public sealed class StoredGuestCredentials
    {
        /// <summary>Creates the stored credentials pair.</summary>
        /// <param name="installSecret">The device's generated install secret.</param>
        /// <param name="refreshToken">The latest sliding refresh token, or null before first login.</param>
        public StoredGuestCredentials(string installSecret, string? refreshToken)
        {
            InstallSecret = installSecret;
            RefreshToken = refreshToken;
        }

        /// <summary>The client-generated install secret.</summary>
        public string InstallSecret { get; }

        /// <summary>The latest refresh token, or null.</summary>
        public string? RefreshToken { get; }
    }

    /// <summary>
    /// Persistence boundary for guest credentials (install secret and refresh token, M1-12 Part C). Pure-C# interface so EditMode tests
    /// run with an in-memory double while runtime builds use <see cref="LocalFileGuestCredentialStore"/>.
    /// </summary>
    public interface IGuestCredentialStore
    {
        /// <summary>Loads the stored guest credentials, or null when none exist (fresh install or after deletion).</summary>
        StoredGuestCredentials? Load();

        /// <summary>Saves the guest credentials atomically.</summary>
        /// <param name="credentials">The credentials to persist.</param>
        void Save(StoredGuestCredentials credentials);

        /// <summary>Deletes all stored guest credentials (for example after account deletion).</summary>
        void Clear();
    }

    /// <summary>
    /// Stores guest credentials in an AES-256-CBC + HMAC-SHA256 authenticated file under <see cref="Application.persistentDataPath"/>,
    /// keyed by a device-bound secret (<see cref="SystemInfo.deviceUniqueIdentifier"/>). Documented threat boundary in
    /// <c>core-instructions/07-security-model.md</c>.
    /// </summary>
    public sealed class LocalFileGuestCredentialStore : IGuestCredentialStore
    {
        /// <summary>File name inside <see cref="Application.persistentDataPath"/>.</summary>
        private const string FileName = "guest-credentials.dat";

        /// <summary>Domain separation salt for deriving encryption and MAC keys.</summary>
        private static readonly byte[] KeySalt = Encoding.UTF8.GetBytes("citybuilder-m1-12-guest-cred-v1");

        /// <summary>Full path to the credential file.</summary>
        private readonly string _filePath;

        /// <summary>Device-bound entropy string.</summary>
        private readonly string _deviceKeyMaterial;

        /// <summary>Creates the store using <see cref="Application.persistentDataPath"/> and <see cref="SystemInfo.deviceUniqueIdentifier"/>.</summary>
        public LocalFileGuestCredentialStore()
            : this(Path.Combine(Application.persistentDataPath, FileName), SystemInfo.deviceUniqueIdentifier ?? "fallback-device")
        {
        }

        /// <summary>Creates the store at an explicit path and key material (for tests).</summary>
        /// <param name="filePath">Target file path.</param>
        /// <param name="deviceKeyMaterial">Device-bound key material.</param>
        public LocalFileGuestCredentialStore(string filePath, string deviceKeyMaterial)
        {
            _filePath = filePath;
            _deviceKeyMaterial = deviceKeyMaterial;
        }

        /// <inheritdoc />
        public StoredGuestCredentials? Load()
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            try
            {
                byte[] blob = File.ReadAllBytes(_filePath);
                // Format: [16-byte IV][32-byte HMAC-SHA256 over IV+cipher][ciphertext]
                if (blob.Length < 16 + 32 + 16)
                {
                    return null;
                }

                (byte[] encKey, byte[] macKey) = DeriveKeys();
                byte[] iv = new byte[16];
                byte[] mac = new byte[32];
                int cipherLen = blob.Length - 48;
                byte[] cipher = new byte[cipherLen];
                Buffer.BlockCopy(blob, 0, iv, 0, 16);
                Buffer.BlockCopy(blob, 16, mac, 0, 32);
                Buffer.BlockCopy(blob, 48, cipher, 0, cipherLen);

                using var hmac = new HMACSHA256(macKey);
                byte[] ivAndCipher = new byte[16 + cipherLen];
                Buffer.BlockCopy(iv, 0, ivAndCipher, 0, 16);
                Buffer.BlockCopy(cipher, 0, ivAndCipher, 16, cipherLen);
                byte[] expectedMac = hmac.ComputeHash(ivAndCipher);
                if (!FixedTimeEquals(mac, expectedMac))
                {
                    return null;
                }

                using var aes = Aes.Create();
                aes.Key = encKey;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using ICryptoTransform decryptor = aes.CreateDecryptor();
                byte[] plain = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
                string text = Encoding.UTF8.GetString(plain);
                string[] parts = text.Split('\n');
                if (parts.Length < 1 || string.IsNullOrEmpty(parts[0]))
                {
                    return null;
                }

                string? refresh = parts.Length >= 2 && !string.IsNullOrEmpty(parts[1]) ? parts[1] : null;
                return new StoredGuestCredentials(parts[0], refresh);
            }
            catch
            {
                return null;
            }
        }

        /// <inheritdoc />
        public void Save(StoredGuestCredentials credentials)
        {
            if (credentials == null)
            {
                throw new ArgumentNullException(nameof(credentials));
            }

            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            (byte[] encKey, byte[] macKey) = DeriveKeys();
            byte[] plain = Encoding.UTF8.GetBytes(credentials.InstallSecret + "\n" + (credentials.RefreshToken ?? string.Empty));
            byte[] iv = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(iv);
            }

            byte[] cipher;
            using (var aes = Aes.Create())
            {
                aes.Key = encKey;
                aes.IV = iv;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                using ICryptoTransform encryptor = aes.CreateEncryptor();
                cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);
            }

            byte[] ivAndCipher = new byte[16 + cipher.Length];
            Buffer.BlockCopy(iv, 0, ivAndCipher, 0, 16);
            Buffer.BlockCopy(cipher, 0, ivAndCipher, 16, cipher.Length);

            byte[] mac;
            using (var hmac = new HMACSHA256(macKey))
            {
                mac = hmac.ComputeHash(ivAndCipher);
            }

            byte[] blob = new byte[16 + 32 + cipher.Length];
            Buffer.BlockCopy(iv, 0, blob, 0, 16);
            Buffer.BlockCopy(mac, 0, blob, 16, 32);
            Buffer.BlockCopy(cipher, 0, blob, 48, cipher.Length);

            File.WriteAllBytes(_filePath, blob);
        }

        /// <inheritdoc />
        public void Clear()
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }

        /// <summary>Derives independent 32-byte AES encryption and HMAC keys from the device key material.</summary>
        private (byte[] EncKey, byte[] MacKey) DeriveKeys()
        {
            using var sha = SHA256.Create();
            byte[] material = Encoding.UTF8.GetBytes(_deviceKeyMaterial);
            byte[] encInput = new byte[KeySalt.Length + material.Length + 1];
            Buffer.BlockCopy(KeySalt, 0, encInput, 0, KeySalt.Length);
            Buffer.BlockCopy(material, 0, encInput, KeySalt.Length, material.Length);
            encInput[encInput.Length - 1] = 1;
            byte[] encKey = sha.ComputeHash(encInput);

            encInput[encInput.Length - 1] = 2;
            byte[] macKey = sha.ComputeHash(encInput);
            return (encKey, macKey);
        }

        /// <summary>Constant-time byte array comparison.</summary>
        private static bool FixedTimeEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }
    }
}
