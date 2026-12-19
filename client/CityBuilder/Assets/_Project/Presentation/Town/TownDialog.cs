#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Town
{
    /// <summary>
    /// The town dialog (M1-06): one popup for the town's questions, built from the kit's dialog: a title, a text, an optional name field, a note
    /// (a refusal or why a name would be refused), Close and the one main action. It loads <c>UI/TownDialog</c> from <c>Resources</c>. It
    /// decides nothing and calls no server: <see cref="TownFlow"/> fills it and sends the command. <c>GameRoot</c> creates it with
    /// <see cref="Create"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownDialog : MonoBehaviour
    {
        /// <summary>The name of the root element in <c>TownDialog.uxml</c>.</summary>
        public const string RootName = "town-root";

        /// <summary>The name of the scrim that is shown and hidden and takes the pointer while shown.</summary>
        public const string ScrimName = "town-scrim";

        /// <summary>The name of the title label.</summary>
        public const string TitleName = "town-title";

        /// <summary>The name of the text label.</summary>
        public const string TextName = "town-text";

        /// <summary>The name of the name field, shown only when the town is named.</summary>
        public const string FieldName = "town-field";

        /// <summary>The name of the note label (a refusal, or why a name would be refused).</summary>
        public const string NoteName = "town-note";

        /// <summary>The name of the Close button.</summary>
        public const string CloseName = "town-close";

        /// <summary>The name of the main action's button.</summary>
        public const string ConfirmName = "town-confirm";

        /// <summary>The layout (UXML), loaded by name from <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/TownDialog";

        /// <summary>The panel settings the UI shares with the other screens.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The scrim's padding in panel units before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>Drawn over the screens and under the re-energize popup (2.7) and the toasts (3), so a result still shows.</summary>
        private const float SortingOrder = 2.6f;

        /// <summary>The UI document of the dialog; null before <see cref="Create"/> made it.</summary>
        private UIDocument? _document;

        /// <summary>The elements the dialog writes to; null until <c>Start</c> found them.</summary>
        private Elements? _elements;

        /// <summary>The title shown.</summary>
        private string _title = string.Empty;

        /// <summary>The text shown.</summary>
        private string _text = string.Empty;

        /// <summary>The note shown.</summary>
        private string _note = string.Empty;

        /// <summary>The main action's label, or null when the dialog offers only Close.</summary>
        private string? _confirmText;

        /// <summary>Whether the name field is shown.</summary>
        private bool _hasField;

        /// <summary>The name field's text to show when the dialog opens.</summary>
        private string _fieldText = string.Empty;

        /// <summary>Whether the main action is on.</summary>
        private bool _canConfirm;

        /// <summary>Whether the dialog is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Whether the main action waits for an answer: its button is off then, so a second press sends nothing.</summary>
        public bool Busy { get; private set; }

        /// <summary>Raised when the player presses the main action.</summary>
        public event Action? ConfirmRequested;

        /// <summary>Raised when the player types in the name field, with its text.</summary>
        public event Action<string>? FieldChanged;

        /// <summary>The root of the dialog's element tree; null when the layout was not loaded.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>
        /// Makes the dialog: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. Returns
        /// null, after logging one error that names the assets, when one is missing.
        /// </summary>
        /// <param name="parent">The object the dialog's object goes under.</param>
        public static TownDialog? Create(Transform parent)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (panelSettings == null || layout == null)
            {
                ClientLog.Error(
                    "TownDialog: cannot show the town dialog, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var dialogObject = new GameObject("Town Dialog");
            dialogObject.transform.SetParent(parent, false);
            dialogObject.SetActive(false);
            var dialog = dialogObject.AddComponent<TownDialog>();
            dialog._document = dialogObject.AddComponent<UIDocument>();
            dialog._document.panelSettings = panelSettings;
            dialog._document.visualTreeAsset = layout;
            dialog._document.sortingOrder = SortingOrder;
            dialogObject.SetActive(true);
            return dialog;
        }

        /// <summary>Opens the dialog with a question: its main action <paramref name="confirmText"/>, or only Close when it is null.</summary>
        /// <param name="title">The title.</param>
        /// <param name="text">The text.</param>
        /// <param name="note">The note in red, or empty.</param>
        /// <param name="confirmText">The main action's label, or null for none.</param>
        public void ShowQuestion(string title, string text, string note, string? confirmText)
        {
            Open(title, text, note, confirmText, false, string.Empty, confirmText != null);
        }

        /// <summary>Opens the dialog with the name field holding <paramref name="fieldText"/>.</summary>
        /// <param name="title">The title.</param>
        /// <param name="fieldText">The text the field starts with.</param>
        /// <param name="note">Why the text would be refused, or empty.</param>
        /// <param name="canSave">Whether Save is on.</param>
        public void ShowNameField(string title, string fieldText, string note, bool canSave)
        {
            Open(title, string.Empty, note, Loc.Get("common.save"), true, fieldText, canSave);
        }

        /// <summary>Changes the note and whether the main action is on, keeping the rest (the player typed).</summary>
        /// <param name="note">The note, or empty.</param>
        /// <param name="canConfirm">Whether the main action is on.</param>
        public void SetNote(string note, bool canConfirm)
        {
            _note = note ?? string.Empty;
            _canConfirm = canConfirm;
            Refresh(false);
        }

        /// <summary>Turns the main action off while its command is on its way, and on again after.</summary>
        /// <param name="busy">True while the command waits for the server.</param>
        public void SetBusy(bool busy)
        {
            Busy = busy;
            Refresh(false);
        }

        /// <summary>Closes the dialog; harmless while it is closed.</summary>
        public void Dismiss()
        {
            IsOpen = false;
            Refresh(false);
        }

        /// <summary>The player pressed the main action: what a finger on the button does, as a call. Does nothing while closed, off or waiting.</summary>
        public void PressConfirm()
        {
            if (IsOpen && !Busy && _canConfirm && _confirmText != null)
            {
                ConfirmRequested?.Invoke();
            }
        }

        /// <summary>
        /// Whether a screen position (pixels, origin bottom left) is over the dialog: the whole screen while it is open, because the scrim takes
        /// the pointer; never while it is closed. False before the UI exists.
        /// </summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return IsOpen && UiRoot.IsOver(Root, screenPosition);
        }

        /// <summary>Opens the dialog with every part given, and writes the field's text once.</summary>
        private void Open(string title, string text, string note, string? confirmText, bool hasField, string fieldText, bool canConfirm)
        {
            _title = title ?? string.Empty;
            _text = text ?? string.Empty;
            _note = note ?? string.Empty;
            _confirmText = confirmText;
            _hasField = hasField;
            _fieldText = fieldText ?? string.Empty;
            _canConfirm = canConfirm;
            Busy = false;
            IsOpen = true;
            Refresh(true);
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the state is shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            Elements? elements = root == null ? null : Elements.Find(root);
            if (root == null || elements == null)
            {
                ClientLog.Error("TownDialog: the layout lacks one of its elements (" + RootName + ", " + ScrimName + ", ... see the name constants).");
                return;
            }

            _elements = elements;
            elements.Confirm.clicked += PressConfirm;
            elements.Close.clicked += Dismiss;
            root!.Q<Button>("town-x").clicked += Dismiss;
            elements.Field.RegisterValueChangedCallback(change => FieldChanged?.Invoke(change.newValue ?? string.Empty));
            elements.Scrim.RegisterCallback<GeometryChangedEvent>(_ => UiRoot.PadBySafeArea(elements.Scrim, BasePadding));
            Refresh(true);
        }

        /// <summary>
        /// Writes the state into the elements; <paramref name="writeField"/> also sets the field's text (only when the dialog opens, so typing is
        /// not undone). Does nothing before the elements exist (<c>Start</c> calls it again).
        /// </summary>
        private void Refresh(bool writeField)
        {
            Elements? e = _elements;
            if (e == null)
            {
                return;
            }

            UiKit.SetShown(e.Scrim, IsOpen);
            e.Title.text = _title;
            e.Text.text = _text;
            UiKit.SetShown(e.Text, _text.Length > 0);
            e.Note.text = _note;
            UiKit.SetShown(e.Note, _note.Length > 0);
            UiKit.SetShown(e.Field, _hasField);
            if (writeField)
            {
                e.Field.SetValueWithoutNotify(_fieldText);
            }

            UiKit.SetShown(e.Confirm, _confirmText != null);
            e.Confirm.text = _confirmText ?? string.Empty;
            e.Confirm.SetEnabled(_canConfirm && !Busy);
        }

        /// <summary>The elements of the layout the dialog writes to, found by name once.</summary>
        private sealed class Elements
        {
            /// <summary>The scrim that is shown and hidden.</summary>
            public VisualElement Scrim = null!;

            /// <summary>The labels.</summary>
            public Label Title = null!, Text = null!, Note = null!;

            /// <summary>The name field.</summary>
            public TextField Field = null!;

            /// <summary>The two buttons.</summary>
            public Button Close = null!, Confirm = null!;

            /// <summary>Finds every element in <paramref name="root"/>; null when one is missing.</summary>
            public static Elements? Find(VisualElement root)
            {
                var found = new Elements
                {
                    Scrim = root.Q<VisualElement>(ScrimName),
                    Title = root.Q<Label>(TitleName),
                    Text = root.Q<Label>(TextName),
                    Note = root.Q<Label>(NoteName),
                    Field = root.Q<TextField>(FieldName),
                    Close = root.Q<Button>(CloseName),
                    Confirm = root.Q<Button>(ConfirmName),
                };
                return found.Scrim != null && found.Title != null && found.Text != null && found.Note != null && found.Field != null
                    && found.Close != null && found.Confirm != null ? found : null;
            }
        }
    }
}
