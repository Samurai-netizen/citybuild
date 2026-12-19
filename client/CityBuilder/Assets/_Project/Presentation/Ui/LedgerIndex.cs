#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// Two independently scrolling panes. Browsing a record only changes visibility. The action inside the record
    /// keeps its own handler and command checks. Keys survive a rebuild even if order slots move.
    /// </summary>
    public sealed class LedgerIndex
    {
        /// <summary>One line of the register and the record it opens.</summary>
        private sealed class Entry
        {
            /// <summary>Stable identity across refreshes.</summary>
            public string Key = string.Empty;
            /// <summary>Navigation target, independent of record availability.</summary>
            public Button Button = null!;
            /// <summary>Full detail, kept bound while out of view.</summary>
            public VisualElement Record = null!;
            /// <summary>Localised title and changing summary.</summary>
            public Label Title = null!, Note = null!;
        }

        /// <summary>One button per item in model order.</summary>
        private readonly ScrollView _list;
        /// <summary>Scrollable detail pane.</summary>
        private readonly ScrollView _detail;
        /// <summary>Optional grouping inside the detail pane.</summary>
        private readonly VisualElement _host;
        /// <summary>Bound pairs indexed like the screen model.</summary>
        private readonly List<Entry> _entries = new List<Entry>();
        /// <summary>Remember the choice when rebuilding the index.</summary>
        private string? _selected;

        /// <summary>Binds both panes and an optional record container.</summary>
        public LedgerIndex(ScrollView list, ScrollView detail, VisualElement? host = null)
        {
            _list = list;
            _detail = detail;
            _host = host ?? detail.contentContainer;
        }

        /// <summary>Adds a navigable row with an optional existing illustration.</summary>
        public void Add(string id, VisualElement record, Texture2D? picture = null, int depth = 0)
        {
            var button = new Button(() => Select(id)) { name = "entry-" + id };
            button.AddToClassList("btn");
            button.AddToClassList("ledger-entry");
            if (depth > 0)
            {
                button.AddToClassList(depth == 1 ? "ledger-branch" : "ledger-leaf");
            }

            if (picture != null)
            {
                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("icon-lg");
                UiIcons.Show(icon, picture);
                button.Add(icon);
            }

            var text = new VisualElement { pickingMode = PickingMode.Ignore };
            text.AddToClassList("ledger-caption");
            var entry = new Entry { Key = id, Button = button, Record = record, Title = new Label(), Note = new Label() };
            entry.Title.AddToClassList("t-body");
            entry.Note.AddToClassList("t-small");
            text.Add(entry.Title);
            text.Add(entry.Note);
            button.Add(text);
            var corner = new VisualElement { pickingMode = PickingMode.Ignore };
            corner.AddToClassList("ledger-cut");
            button.Add(corner);
            _entries.Add(entry);
            _list.Add(button);
            BookSurface.Apply(button);
            BookSurface.Apply(record);
            _host.Add(record);
            record.style.display = DisplayStyle.None;
            if (id == _selected)
            {
                Select(id);
            }
        }

        /// <summary>Updates just the text and readiness mark. Never resets scrolling on clock ticks.</summary>
        public void Write(int index, string title, string note, bool ready)
        {
            Entry entry = _entries[index];
            entry.Title.text = title;
            entry.Note.text = note;
            UiKit.SetShown(entry.Note, note.Length > 0);
            entry.Button.EnableInClassList("ledger-ready", ready);
        }

        /// <summary>Shows exactly one record and starts it at its top.</summary>
        public void Select(string id)
        {
            _selected = id;
            foreach (Entry entry in _entries)
            {
                bool active = entry.Key == id;
                entry.Button.EnableInClassList("ledger-current", active);
                entry.Record.style.display = active ? DisplayStyle.Flex : DisplayStyle.None;
            }

            _detail.scrollOffset = Vector2.zero;
        }

        /// <summary>Begins a refresh without forgetting the current key.</summary>
        public void Clear()
        {
            _entries.Clear();
            _list.Clear();
            _host.Clear();
        }

        /// <summary>Uses the first entry on initial display or if the selected record expired.</summary>
        public void Finish()
        {
            foreach (Entry entry in _entries)
            {
                if (entry.Key == _selected)
                {
                    return;
                }
            }

            if (_entries.Count > 0)
            {
                Select(_entries[0].Key);
            }
            else
            {
                _selected = null;
            }
        }
    }
}
