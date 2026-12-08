#nullable enable
using System;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The check a town's name passes (M1-06; <c>22</c> → Ownership: other players may see it from Era II): the content's length range and deny
    /// list, and the character rule here. The server refuses a bad name before it locks the city; the client shows the same reason as the
    /// player types. Pure: it depends on the content and the text only.
    /// </summary>
    public static class TownNameRules
    {
        /// <summary>The first rule the name breaks, or null when it is a valid town name. The name is checked as given: nothing is trimmed.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="name">The proposed name; null counts as empty.</param>
        /// <returns>Null for a valid name; otherwise, in this order, <see cref="TownNameError.Unavailable"/>, <see cref="TownNameError.TooShort"/>,
        /// <see cref="TownNameError.TooLong"/>, <see cref="TownNameError.InvalidCharacter"/>, <see cref="TownNameError.Denied"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        public static TownNameError? Check(GameContent content, string? name)
        {
            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return Check(content.TownName, name);
        }

        /// <summary>The first rule the name breaks under these rules, or null when it passes; the content check of the default name uses it.</summary>
        /// <param name="rules">The town-name rules; null when the content has none.</param>
        /// <param name="name">The proposed name; null counts as empty.</param>
        /// <returns>As <see cref="Check(GameContent, string)"/>.</returns>
        public static TownNameError? Check(TownNameDefinition? rules, string? name)
        {
            if (rules is null)
            {
                return TownNameError.Unavailable;
            }

            string text = name ?? string.Empty;
            if (text.Length < rules.MinLength)
            {
                return TownNameError.TooShort;
            }

            if (text.Length > rules.MaxLength)
            {
                return TownNameError.TooLong;
            }

            if (!HasAllowedCharacters(text))
            {
                return TownNameError.InvalidCharacter;
            }

            string lower = text.ToLowerInvariant();
            for (int index = 0; index < rules.Deny.Count; index++)
            {
                if (lower.Contains(rules.Deny[index], StringComparison.Ordinal))
                {
                    return TownNameError.Denied;
                }
            }

            return null;
        }

        /// <summary>
        /// Letters (of any script) and digits, with single spaces, hyphens and apostrophes between them: the first and last character is a letter
        /// or a digit, and no two spaces follow each other.
        /// </summary>
        private static bool HasAllowedCharacters(string text)
        {
            for (int index = 0; index < text.Length; index++)
            {
                char character = text[index];
                bool edge = index == 0 || index == text.Length - 1;
                if (char.IsLetterOrDigit(character))
                {
                    continue;
                }

                bool joiner = character == ' ' || character == '-' || character == '\'';
                if (!joiner || edge || (character == ' ' && text[index - 1] == ' '))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
