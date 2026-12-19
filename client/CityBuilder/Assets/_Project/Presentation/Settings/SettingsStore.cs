#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Settings
{
    /// <summary>
    /// Key-value persistence for player settings (M1-07 part C). Abstracted behind an interface so <see cref="SettingsModel"/> stays pure C#
    /// and restart survival is tested deterministically in EditMode without touching global <see cref="PlayerPrefs"/>.
    /// </summary>
    public interface ISettingsStore
    {
        /// <summary>Reads a string value for <paramref name="key"/>, or <paramref name="defaultValue"/> when absent.</summary>
        string GetString(string key, string defaultValue);

        /// <summary>Stores a string <paramref name="value"/> for <paramref name="key"/>.</summary>
        void SetString(string key, string value);

        /// <summary>Reads a float value for <paramref name="key"/>, or <paramref name="defaultValue"/> when absent.</summary>
        float GetFloat(string key, float defaultValue);

        /// <summary>Stores a float <paramref name="value"/> for <paramref name="key"/>.</summary>
        void SetFloat(string key, float value);

        /// <summary>Reads an integer value for <paramref name="key"/>, or <paramref name="defaultValue"/> when absent.</summary>
        int GetInt(string key, int defaultValue);

        /// <summary>Stores an integer <paramref name="value"/> for <paramref name="key"/>.</summary>
        void SetInt(string key, int value);

        /// <summary>Flushes pending writes to storage.</summary>
        void Save();
    }

    /// <summary>In-memory <see cref="ISettingsStore"/> for EditMode and PlayMode tests.</summary>
    public sealed class InMemorySettingsStore : ISettingsStore
    {
        /// <summary>Stored string values keyed by setting name.</summary>
        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>();

        /// <summary>Stored float values keyed by setting name.</summary>
        private readonly Dictionary<string, float> _floats = new Dictionary<string, float>();

        /// <summary>Stored integer values keyed by setting name.</summary>
        private readonly Dictionary<string, int> _ints = new Dictionary<string, int>();

        /// <summary>Number of times <see cref="Save"/> was called.</summary>
        public int SaveCount { get; private set; }

        /// <inheritdoc />
        public string GetString(string key, string defaultValue) => _strings.TryGetValue(key, out string value) ? value : defaultValue;

        /// <inheritdoc />
        public void SetString(string key, string value) => _strings[key] = value;

        /// <inheritdoc />
        public float GetFloat(string key, float defaultValue) => _floats.TryGetValue(key, out float value) ? value : defaultValue;

        /// <inheritdoc />
        public void SetFloat(string key, float value) => _floats[key] = value;

        /// <inheritdoc />
        public int GetInt(string key, int defaultValue) => _ints.TryGetValue(key, out int value) ? value : defaultValue;

        /// <inheritdoc />
        public void SetInt(string key, int value) => _ints[key] = value;

        /// <inheritdoc />
        public void Save() => SaveCount++;
    }

    /// <summary><see cref="ISettingsStore"/> backed by Unity's <see cref="PlayerPrefs"/> under the <c>cb.settings.</c> prefix.</summary>
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        /// <summary>Prefix applied to every key stored in <see cref="PlayerPrefs"/>.</summary>
        private const string Prefix = "cb.settings.";

        /// <inheritdoc />
        public string GetString(string key, string defaultValue) => PlayerPrefs.GetString(Prefix + key, defaultValue);

        /// <inheritdoc />
        public void SetString(string key, string value) => PlayerPrefs.SetString(Prefix + key, value);

        /// <inheritdoc />
        public float GetFloat(string key, float defaultValue) => PlayerPrefs.GetFloat(Prefix + key, defaultValue);

        /// <inheritdoc />
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(Prefix + key, value);

        /// <inheritdoc />
        public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(Prefix + key, defaultValue);

        /// <inheritdoc />
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(Prefix + key, value);

        /// <inheritdoc />
        public void Save() => PlayerPrefs.Save();
    }
}
