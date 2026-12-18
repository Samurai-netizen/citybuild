#nullable enable

using System;
using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>An immutable key-to-string lookup table loaded from a plain JSON object (M1-07).</summary>
    public sealed class StringTable
    {
        /// <summary>An empty table with no entries.</summary>
        public static readonly StringTable Empty = new StringTable(new Dictionary<string, string>(StringComparer.Ordinal));

        /// <summary>Underlying ordinal key-value map.</summary>
        private readonly Dictionary<string, string> _entries;

        /// <summary>Creates a table from an existing dictionary copy.</summary>
        public StringTable(IReadOnlyDictionary<string, string> entries)
        {
            _entries = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> pair in entries)
            {
                _entries[pair.Key] = pair.Value;
            }
        }

        /// <summary>Number of entries in the table.</summary>
        public int Count => _entries.Count;

        /// <summary>All keys present in the table.</summary>
        public IReadOnlyCollection<string> Keys => _entries.Keys;

        /// <summary>Parses a flat JSON object (<c>{"key": "value"}</c>) into a <see cref="StringTable"/>.</summary>
        public static StringTable ParseJson(string json)
        {
            throw new NotImplementedException();
        }

        /// <summary>Looks up <paramref name="key"/> in the table.</summary>
        public bool TryGet(string key, out string value)
        {
            throw new NotImplementedException();
        }
    }
}
