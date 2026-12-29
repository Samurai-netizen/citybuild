#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation.State;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>The survey office's ordered queue and tile-picking controls.</summary>
    internal sealed class SurveyQueueView
    {
        /// <summary>Container attached below the worker controls.</summary>
        private readonly VisualElement _root = new VisualElement();

        /// <summary>The queue heading, including the current limit.</summary>
        private readonly Label _title = new Label();

        /// <summary>Instructions or what is blocking survey work.</summary>
        private readonly Label _message = new Label();

        /// <summary>The ordered tile rows.</summary>
        private readonly VisualElement _rows = new VisualElement();

        /// <summary>The button that opens the editor.</summary>
        private readonly Button _edit;

        /// <summary>The button that saves the draft.</summary>
        private readonly Button _save;

        /// <summary>The button that discards the draft.</summary>
        private readonly Button _discard;

        /// <summary>A cached copy of the displayed order.</summary>
        private readonly List<SurveyTile> _tiles = new List<SurveyTile>();

        /// <summary>The callback for moving a draft tile earlier.</summary>
        private readonly Action<int> _moveUp;

        /// <summary>The callback for removing a draft tile.</summary>
        private readonly Action<int> _remove;

        /// <summary>Whether the current set of rows has editing controls.</summary>
        private bool _editing;

        /// <summary>The first row's label, updated as work progresses.</summary>
        private Label? _activeLabel;

        /// <summary>Builds controls that stay attached to the inspector between snapshots.</summary>
        public SurveyQueueView(VisualElement parent, Action edit, Action save, Action discard, Action<int> moveUp, Action<int> remove)
        {
            _moveUp = moveUp;
            _remove = remove;
            _root.AddToClassList("box");
            _root.AddToClassList("box--light");
            _root.Add(_title);
            _root.Add(_message);
            _message.style.whiteSpace = WhiteSpace.Normal;
            _root.Add(_rows);
            _edit = AddButton(_root, "survey.edit", edit);
            _save = AddButton(_root, "survey.save", save);
            _discard = AddButton(_root, "survey.discard", discard);
            parent.Add(_root);
            Hide();
        }

        /// <summary>Hides the survey controls for other buildings.</summary>
        public void Hide() => _root.style.display = DisplayStyle.None;

        /// <summary>Displays the office's current plan, staffing and progress.</summary>
        public void Show(IReadOnlyList<SurveyTile> tiles, int limit, int percent, bool editing, bool enabled, string message)
        {
            _root.style.display = DisplayStyle.Flex;
            _title.text = Loc.Format("survey.title", tiles.Count, limit);
            _message.text = message;
            _message.style.display = message.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            _edit.style.display = editing ? DisplayStyle.None : DisplayStyle.Flex;
            _edit.SetEnabled(enabled);
            _save.style.display = editing ? DisplayStyle.Flex : DisplayStyle.None;
            _save.SetEnabled(enabled);
            _discard.style.display = editing ? DisplayStyle.Flex : DisplayStyle.None;
            if (_editing != editing || !_tiles.SequenceEqual(tiles))
            {
                _editing = editing;
                _tiles.Clear();
                _tiles.AddRange(tiles);
                RenderRows();
            }

            if (_activeLabel != null && !editing)
            {
                _activeLabel.text = Loc.Format("survey.progress", tiles[0].X, tiles[0].Y, percent);
            }
        }

        /// <summary>Builds rows only when the queue or edit mode changes.</summary>
        private void RenderRows()
        {
            _rows.Clear();
            _activeLabel = null;
            for (int index = 0; index < _tiles.Count; index++)
            {
                int slot = index;
                SurveyTile tile = _tiles[index];
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                var label = new Label(Loc.Format("survey.tile", tile.X, tile.Y));
                label.style.flexGrow = 1;
                row.Add(label);
                if (index == 0)
                {
                    _activeLabel = label;
                }

                if (_editing)
                {
                    if (index > 0)
                    {
                        AddButton(row, "survey.up", () => _moveUp(slot));
                    }

                    AddButton(row, "survey.remove", () => _remove(slot));
                }

                _rows.Add(row);
            }
        }

        /// <summary>Adds a button using the inspector button theme.</summary>
        private static Button AddButton(VisualElement parent, string key, Action clicked)
        {
            var button = new Button(clicked) { text = Loc.Get(key) };
            button.AddToClassList("btn");
            button.AddToClassList("btn--sm");
            parent.Add(button);
            return button;
        }
    }
}
