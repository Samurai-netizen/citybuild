#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Town
{
    /// <summary>
    /// The town-name field (M1-06, <c>22</c> → Ownership): it starts with the town's name, says why a typed name would be refused (the engine's
    /// <see cref="TownNameRules"/>, the rules the server checks before the lock) and offers Save only for a valid name that differs from the
    /// current one. The server checks the name again.
    /// </summary>
    public sealed class TownNameFieldModel
    {
        /// <summary>The content whose rules judge a name.</summary>
        private readonly GameContent _content;

        /// <summary>The name the town has now.</summary>
        private readonly string _current;

        /// <summary>Creates the field for <paramref name="city"/>, its text the town's name.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="city">The displayed city.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TownNameFieldModel(GameContent content, CityState city)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _current = DisplayName(content, city ?? throw new ArgumentNullException(nameof(city)));
            Text = _current;
            MessageText = content.TownName == null ? Unavailable : string.Empty;
        }

        /// <summary>What a field over content without town-name rules says.</summary>
        private const string Unavailable = "This town can't be named yet";

        /// <summary>The text in the field.</summary>
        public string Text { get; private set; }

        /// <summary>Why the text would be refused, or empty.</summary>
        public string MessageText { get; private set; }

        /// <summary>Whether Save is offered: the text passes the rules and differs from the town's name.</summary>
        public bool CanSave => MessageText.Length == 0 && Text != _current;

        /// <summary>The town's name to show (the HUD, the field): the city's, else the content's default, else empty.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="city">The displayed city.</param>
        /// <returns>The name.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string DisplayName(GameContent content, CityState city)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            return city.TownName ?? content.TownName?.DefaultName ?? string.Empty;
        }

        /// <summary>The player typed: keeps the text and says why it would be refused.</summary>
        /// <param name="text">The field's text; null counts as empty.</param>
        public void SetText(string? text)
        {
            Text = text ?? string.Empty;
            TownNameError? error = TownNameRules.Check(_content, Text);
            MessageText = error.HasValue ? MessageOf(error.Value) : string.Empty;
        }

        /// <summary>The player pressed Save.</summary>
        /// <param name="intent">The rename intent, or null when <see cref="CanSave"/> is false.</param>
        /// <returns>True when there is an intent to send.</returns>
        public bool TryConfirm(out CommandIntent? intent)
        {
            intent = CanSave ? CommandIntent.RenameCity(Text) : null;
            return intent != null;
        }

        /// <summary>The sentence for a refusal of the rules.</summary>
        private string MessageOf(TownNameError error)
        {
            TownNameDefinition? rules = _content.TownName;
            switch (error)
            {
                case TownNameError.TooShort:
                    return "At least " + rules!.MinLength.ToString(CultureInfo.InvariantCulture) + " characters";
                case TownNameError.TooLong:
                    return "At most " + rules!.MaxLength.ToString(CultureInfo.InvariantCulture) + " characters";
                case TownNameError.InvalidCharacter:
                    return "Only letters, digits, single spaces, - and '";
                case TownNameError.Denied:
                    return "That name isn't allowed";
                default:
                    return Unavailable;
            }
        }
    }
}
