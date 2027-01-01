#nullable enable

using System;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Characters
{
    /// <summary>Displays localized dialogue and a named character pose in a reusable UI Toolkit template.</summary>
    public sealed class CharacterPopupView
    {
        /// <summary>The shared template under Resources.</summary>
        public const string LayoutPath = "UI/CharacterPopup";

        /// <summary>The template's visible container.</summary>
        private readonly VisualElement _panel;

        /// <summary>The transparent character image.</summary>
        private readonly VisualElement _portrait;

        /// <summary>The portrait's art-free fallback.</summary>
        private readonly Label _initials;

        /// <summary>The localized nameplate.</summary>
        private readonly Label _name;

        /// <summary>The main dialogue line.</summary>
        private readonly Label _line;

        /// <summary>The optional next action.</summary>
        private readonly Label _hint;

        /// <summary>The button acknowledges this line.</summary>
        private readonly Button _dismiss;

        /// <summary>The last character resource read by this view.</summary>
        private CharacterDefinition? _character;

        /// <summary>The last character id sent to the view.</summary>
        private string? _id;

        /// <summary>The last pose requested on the current character.</summary>
        private string? _pose;

        /// <summary>Binds the shared popup markup already cloned by the caller.</summary>
        public CharacterPopupView(VisualElement panel)
        {
            _panel = panel;
            _portrait = panel.Q<VisualElement>("tutorial-portrait");
            _initials = panel.Q<Label>("tutorial-initials");
            _name = panel.Q<Label>("tutorial-advisor-name");
            _line = panel.Q<Label>("tutorial-line");
            _hint = panel.Q<Label>("tutorial-hint");
            _dismiss = panel.Q<Button>("tutorial-dismiss");
            _dismiss.clicked += () => Dismissed?.Invoke();
        }

        /// <summary>Raised after the player acknowledges the displayed line.</summary>
        public event Action? Dismissed;

        /// <summary>Publishes one localized line with an optional action hint.</summary>
        public void Show(string characterId, string pose, string line, string hint = "")
        {
            if (_id != characterId)
            {
                TextAsset? definition = Resources.Load<TextAsset>("UI/Characters/" + characterId);
                _character = definition == null ? null : CharacterDefinition.FromJson(definition.text);
                _id = characterId;
                _pose = null;
            }

            if (_pose != pose)
            {
                Texture2D? portrait = null;

                // Keep the found texture rather than loading it a second time after resolving its path.
                bool LoadPortrait(string path)
                {
                    portrait = Resources.Load<Texture2D>(path);
                    return portrait != null;
                }

                _character?.FindPortrait(pose, LoadPortrait);
                _portrait.style.backgroundImage = portrait == null ? StyleKeyword.None : new StyleBackground(portrait);
                UiKit.SetShown(_portrait, portrait != null);
                UiKit.SetShown(_initials, portrait == null);
                _pose = pose;
            }

            _name.text = _character == null ? characterId : Loc.Get(_character.NameKey);
            _initials.text = _character == null ? string.Empty : Loc.Get(_character.InitialsKey);
            _line.text = line;
            _hint.text = hint;
            UiKit.SetShown(_hint, hint.Length != 0);
            UiKit.SetShown(_panel, true);
        }

        /// <summary>Hides the line and removes its button from hit testing.</summary>
        public void Hide() => UiKit.SetShown(_panel, false);
    }
}
