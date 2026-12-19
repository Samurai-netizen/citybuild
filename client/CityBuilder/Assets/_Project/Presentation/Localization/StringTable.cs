#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// An immutable key-to-string lookup table loaded from a flat JSON object (<c>{"key": "value"}</c>, M1-07). Uses a self-contained RFC 8259
    /// flat string-map parser so <c>CityBuilder.Client.Presentation</c> stays free of external precompiled library references (<c>ClientAssemblyTests</c>).
    /// </summary>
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
            if (string.IsNullOrWhiteSpace(json))
            {
                return Empty;
            }

            int index = 0;
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '{')
            {
                throw new FormatException("StringTable JSON must start with '{'.");
            }

            index++;
            var parsed = new Dictionary<string, string>(StringComparer.Ordinal);
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == '}')
            {
                return Empty;
            }

            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                string key = ReadString(json, ref index);
                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] != ':')
                {
                    throw new FormatException("Expected ':' after JSON key at index " + index + ".");
                }

                index++;
                SkipWhitespace(json, ref index);
                string value = ReadString(json, ref index);
                parsed[key] = value;

                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',')
                {
                    index++;
                    continue;
                }

                if (index < json.Length && json[index] == '}')
                {
                    return parsed.Count == 0 ? Empty : new StringTable(parsed);
                }

                throw new FormatException("Expected ',' or '}' in JSON object at index " + index + ".");
            }

            throw new FormatException("Unterminated JSON object.");
        }

        /// <summary>Looks up <paramref name="key"/> in the table.</summary>
        public bool TryGet(string key, out string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                value = string.Empty;
                return false;
            }

            if (_entries.TryGetValue(key, out string? found) && found != null)
            {
                value = found;
                return true;
            }

            value = string.Empty;
            return false;
        }

        /// <summary>Advances <paramref name="index"/> past any JSON whitespace characters.</summary>
        private static void SkipWhitespace(string json, ref int index)
        {
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }
        }

        /// <summary>Reads a JSON string literal starting at <paramref name="index"/>, decoding standard escape sequences.</summary>
        private static string ReadString(string json, ref int index)
        {
            if (index >= json.Length || json[index] != '"')
            {
                throw new FormatException("Expected '\"' at index " + index + ".");
            }

            index++;
            var sb = new StringBuilder();
            while (index < json.Length)
            {
                char ch = json[index++];
                if (ch == '"')
                {
                    return sb.ToString();
                }

                if (ch != '\\')
                {
                    sb.Append(ch);
                    continue;
                }

                if (index >= json.Length)
                {
                    throw new FormatException("Unterminated escape sequence in JSON string.");
                }

                char esc = json[index++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (index + 4 > json.Length)
                        {
                            throw new FormatException("Incomplete \\u escape in JSON string.");
                        }

                        string hex = json.Substring(index, 4);
                        sb.Append((char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        index += 4;
                        break;
                    default:
                        throw new FormatException("Unknown JSON escape '\\" + esc + "'.");
                }
            }

            throw new FormatException("Unterminated JSON string.");
        }
    }
}
