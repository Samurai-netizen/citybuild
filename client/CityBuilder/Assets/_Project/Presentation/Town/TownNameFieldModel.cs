#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Town
{
    /// <summary>
    /// The town-name field (M1-06, localized in M1-07): starts with the town's name, says why a typed name would be refused
    /// (<see cref="TownNameRules"/>) and offers Save only for a valid name that differs from the current one.
    /// </summary>
    public sealed class TownNameFieldModel
    {
        /// <summary>The content whose rules judge a name.</summary>
        private readonly GameContent _content;

        /// <summary>The name the town has now.</summary>
        private readonly string _current;

        /// <summary>Creates the field for <paramref name="city"/>, its text the town's name.</summary>
        public TownNameFieldModel(GameContent content, CityState city)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _current = DisplayName(content, city ?? throw new ArgumentNullException(nameof(city)));
            Text = _current;
            MessageText = content.TownName == null ? Loc.Get("town.name.unavailable") : string.Empty;
        }

        /// <summary>The text in the field.</summary>
        public string Text { get; private set; }

        /// <summary>Why the text would be refused, or empty.</summary>
        public string MessageText { get; private set; }

        /// <summary>Whether Save is offered: the text passes the rules and differs from the town's name.</summary>
        public bool CanSave => MessageText.Length == 0 && Text != _current;

        /// <summary>The town's name to show (the HUD, the field): the city's, else the localized default, else empty.</summary>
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

            if (city.TownName != null)
            {
                return city.TownName;
            }

            return content.TownName == null ? string.Empty : Loc.Content("town", "default_name", content.TownName.DefaultName);
        }

        /// <summary>The player typed: keeps the text and says why it would be refused.</summary>
        public void SetText(string? text)
        {
            Text = text ?? string.Empty;
            TownNameError? error = TownNameRules.Check(_content, Text);
            MessageText = error.HasValue ? MessageOf(error.Value) : string.Empty;
        }

        /// <summary>The player pressed Save.</summary>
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
                    return Loc.Format("town.name.too_short", rules!.MinLength.ToString(CultureInfo.InvariantCulture));
                case TownNameError.TooLong:
                    return Loc.Format("town.name.too_long", rules!.MaxLength.ToString(CultureInfo.InvariantCulture));
                case TownNameError.InvalidCharacter:
                    return Loc.Get("town.name.invalid_char");
                case TownNameError.Denied:
                    return Loc.Get("town.name.denied");
                default:
                    return Loc.Get("town.name.unavailable");
            }
        }
    }
}
