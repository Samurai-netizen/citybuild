#nullable enable
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>Displays one selected record next to a browsable catalogue.</summary>
    public sealed class LedgerIndex
    {
        /// <summary>Binds the two panes.</summary>
        public LedgerIndex(ScrollView list, ScrollView detail) { }
        /// <summary>Adds an available record.</summary>
        public void Add(string id, VisualElement record) { }
        /// <summary>Shows the record with this identity.</summary>
        public void Select(string id) { }
        /// <summary>Begins a refresh.</summary>
        public void Clear() { }
        /// <summary>Falls back when the selected record has gone.</summary>
        public void Finish() { }
    }
}
