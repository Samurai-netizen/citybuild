#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>
    /// Thin UI Toolkit component for the M1-10 part C first-run sequence (3 premise cards + name-your-town dialog) and the
    /// one-time notification-permission pre-prompt shown when the player starts their first long research.
    /// </summary>
    public sealed class FirstRunOverlay : MonoBehaviour
    {
        /// <summary>UXML resource path under <c>Resources/</c>.</summary>
        public const string LayoutPath = "UI/FirstRunOverlay";

        /// <summary>Shared panel settings resource path.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>Sort order above tutorial banner and standard sheets.</summary>
        public const float SortOrder = 40f;

        /// <summary>Root element name.</summary>
        public const string RootName = "firstrun-root";

        /// <summary>Scrim container name.</summary>
        public const string ScrimName = "firstrun-scrim";

        /// <summary>Premise card container name.</summary>
        public const string PremiseCardName = "firstrun-premise-card";

        /// <summary>Premise close button name.</summary>
        public const string PremiseCloseName = "firstrun-premise-close";

        /// <summary>Premise title label name.</summary>
        public const string PremiseTitleName = "firstrun-premise-title";

        /// <summary>Premise illustration container name.</summary>
        public const string PremisePictureName = "firstrun-premise-picture";

        /// <summary>Premise story body label name.</summary>
        public const string PremiseBodyName = "firstrun-premise-body";

        /// <summary>Premise skip button name.</summary>
        public const string PremiseSkipName = "firstrun-premise-skip";

        /// <summary>Premise next/begin button name.</summary>
        public const string PremiseNextName = "firstrun-premise-next";

        /// <summary>Name-your-town card container name.</summary>
        public const string NameCardName = "firstrun-name-card";

        /// <summary>Name-your-town close button name.</summary>
        public const string NameCloseName = "firstrun-name-close";

        /// <summary>Name-your-town input field name.</summary>
        public const string NameInputName = "firstrun-name-input";

        /// <summary>Name-your-town validation error label name.</summary>
        public const string NameErrorName = "firstrun-name-error";

        /// <summary>Name-your-town later button name.</summary>
        public const string NameLaterName = "firstrun-name-later";

        /// <summary>Name-your-town confirm button name.</summary>
        public const string NameConfirmName = "firstrun-name-confirm";

        /// <summary>Notification pre-prompt card container name.</summary>
        public const string NotifyCardName = "firstrun-notify-card";

        /// <summary>Notification pre-prompt close button name.</summary>
        public const string NotifyCloseName = "firstrun-notify-close";

        /// <summary>Notification pre-prompt later button name.</summary>
        public const string NotifyLaterName = "firstrun-notify-later";

        /// <summary>Notification pre-prompt allow button name.</summary>
        public const string NotifyAllowName = "firstrun-notify-allow";

        /// <summary>Marks the next control in the opening story and town naming flow.</summary>
        private const string GuideTargetClass = "firstrun-guide-target";

        /// <summary>UIDocument owning this overlay's tree.</summary>
        private UIDocument? _document;

        /// <summary>First-run flow model.</summary>
        private FirstRunFlowModel? _flow;

        /// <summary>Town name validator model while on the naming card.</summary>
        private TownNameFieldModel? _nameField;

        /// <summary>Whether the notification pre-prompt card is currently shown.</summary>
        private bool _notifyPromptOpen;

        /// <summary>Cached visual element containers for the scrim, cards, and premise illustration.</summary>
        private VisualElement? _scrim, _premiseCard, _premisePicture, _nameCard, _notifyCard;

        /// <summary>Cached labels for the premise title/body and town-name validation message.</summary>
        private Label? _premiseTitle, _premiseBody, _nameError;

        /// <summary>Cached primary action buttons for the premise and town-naming cards.</summary>
        private Button? _premiseNext, _nameConfirm;

        /// <summary>Cached town-name input field.</summary>
        private TextField? _nameInput;

        /// <summary>Raised when the player submits a valid town name from the first-run naming card.</summary>
        public event Action<string>? TownNameSubmitted;

        /// <summary>Raised when the player allows notifications on the one-time pre-prompt.</summary>
        public event Action? NotificationsAllowed;

        /// <summary>Raised when the player defers or closes the one-time notification pre-prompt.</summary>
        public event Action? NotificationsDeferred;

        /// <summary>Creates the overlay under <paramref name="parent"/>, or returns null when assets are missing.</summary>
        public static FirstRunOverlay? Create(Transform parent, FirstRunFlowModel flow)
        {
            PanelSettings? settings = Resources.Load<PanelSettings>(PanelSettingsPath);
            VisualTreeAsset? layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (settings == null || layout == null)
            {
                ClientLog.Error("FirstRunOverlay: missing UI/PanelSettings or " + LayoutPath);
                return null;
            }

            var host = new GameObject("FirstRunOverlay");
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            UIDocument document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = layout;
            document.sortingOrder = SortOrder;
            FirstRunOverlay overlay = host.AddComponent<FirstRunOverlay>();
            overlay._document = document;
            overlay._flow = flow;
            host.SetActive(true);
            return overlay;
        }

        /// <summary>Whether the notification modal is covering the town.</summary>
        public bool HasNotificationPrompt => _notifyPromptOpen;

        /// <summary>Returns whether a screen-space pointer lies over an open card or scrim of this overlay.</summary>
        public bool IsOverUi(Vector2 screenPosition) => UiRoot.IsOver(_document?.rootVisualElement, screenPosition);

        /// <summary>Binds the opening draft once per session. A display refresh must also preserve an intentionally empty field.</summary>
        public void SetTownContext(GameContent content, CityState city)
        {
            if (_nameField != null)
            {
                return;
            }

            _nameField = new TownNameFieldModel(content, city);
            _nameInput?.SetValueWithoutNotify(_nameField.Text);
            RefreshNameValidation();
        }

        /// <summary>Opens the one-time notification-permission pre-prompt dialog.</summary>
        public void ShowNotificationPrompt()
        {
            _notifyPromptOpen = true;
            Refresh();
        }

        /// <summary>Closes the notification-permission pre-prompt dialog.</summary>
        public void CloseNotificationPrompt()
        {
            _notifyPromptOpen = false;
            Refresh();
        }

        /// <summary>Wires elements and events once the UI tree is built.</summary>
        private void Start()
        {
            if (_document == null || _document.rootVisualElement == null)
            {
                return;
            }

            VisualElement root = _document.rootVisualElement;
            VisualElement? layer = root.Q<VisualElement>(RootName);
            if (layer != null)
            {
                UiRoot.BindAndPadBySafeArea(layer, 8f);
            }

            UxmlLocalizer.Apply(root);

            _scrim = root.Q<VisualElement>(ScrimName);
            _premiseCard = root.Q<VisualElement>(PremiseCardName);
            _premiseTitle = root.Q<Label>(PremiseTitleName);
            _premisePicture = root.Q<VisualElement>(PremisePictureName);
            _premiseBody = root.Q<Label>(PremiseBodyName);
            _premiseNext = root.Q<Button>(PremiseNextName);
            _nameCard = root.Q<VisualElement>(NameCardName);
            _nameInput = root.Q<TextField>(NameInputName);
            _nameError = root.Q<Label>(NameErrorName);
            _nameConfirm = root.Q<Button>(NameConfirmName);
            _notifyCard = root.Q<VisualElement>(NotifyCardName);

            Button? premiseClose = root.Q<Button>(PremiseCloseName);
            if (premiseClose != null)
            {
                premiseClose.clicked += () => _flow?.Complete();
            }

            Button? premiseSkip = root.Q<Button>(PremiseSkipName);
            if (premiseSkip != null)
            {
                premiseSkip.clicked += () => _flow?.Skip();
            }

            if (_premiseNext != null)
            {
                _premiseNext.AddToClassList(GuideTargetClass);
                _premiseNext.clicked += () => _flow?.Next();
            }

            Button? nameClose = root.Q<Button>(NameCloseName);
            if (nameClose != null)
            {
                nameClose.clicked += () => _flow?.Complete();
            }

            Button? nameLater = root.Q<Button>(NameLaterName);
            if (nameLater != null)
            {
                nameLater.clicked += () => _flow?.Complete();
            }

            if (_nameInput != null)
            {
                // GameRoot supplies the context before Start when the opening snapshot is already available.
                _nameInput.SetValueWithoutNotify(_nameField?.Text ?? string.Empty);
                _nameInput.RegisterValueChangedCallback(evt =>
                {
                    if (_nameField != null)
                    {
                        _nameField.SetText(evt.newValue);
                        RefreshNameValidation();
                    }
                });
            }

            if (_nameConfirm != null)
            {
                _nameConfirm.clicked += () =>
                {
                    if (_flow?.Stage == FirstRunStage.NameTown && _nameField != null && _nameField.CanSave)
                    {
                        string chosen = _nameField.Text;
                        _flow?.Complete();
                        TownNameSubmitted?.Invoke(chosen);
                    }
                };
            }

            Button? notifyClose = root.Q<Button>(NotifyCloseName);
            if (notifyClose != null)
            {
                notifyClose.clicked += DeferNotifications;
            }

            Button? notifyLater = root.Q<Button>(NotifyLaterName);
            if (notifyLater != null)
            {
                notifyLater.clicked += DeferNotifications;
            }

            Button? notifyAllow = root.Q<Button>(NotifyAllowName);
            if (notifyAllow != null)
            {
                notifyAllow.clicked += () =>
                {
                    _notifyPromptOpen = false;
                    Refresh();
                    NotificationsAllowed?.Invoke();
                };
            }

            if (_flow != null)
            {
                _flow.Changed += Refresh;
            }

            Refresh();
        }

        /// <summary>Unsubscribes from the flow model.</summary>
        private void OnDestroy()
        {
            if (_flow != null)
            {
                _flow.Changed -= Refresh;
            }
        }

        /// <summary>Defers the notification prompt and raises <see cref="NotificationsDeferred"/>.</summary>
        private void DeferNotifications()
        {
            _notifyPromptOpen = false;
            Refresh();
            NotificationsDeferred?.Invoke();
        }

        /// <summary>Synchronizes the visible card and its contents with the current state.</summary>
        private void Refresh()
        {
            if (_scrim == null)
            {
                return;
            }

            FirstRunStage stage = _flow?.Stage ?? FirstRunStage.Inactive;
            bool showPremise = stage == FirstRunStage.Premise;
            bool showName = stage == FirstRunStage.NameTown;
            bool showNotify = !showPremise && !showName && _notifyPromptOpen;
            bool anyOpen = showPremise || showName || showNotify;

            UiKit.SetShown(_scrim, anyOpen);
            if (_premiseCard != null)
            {
                UiKit.SetShown(_premiseCard, showPremise);
            }

            if (_nameCard != null)
            {
                UiKit.SetShown(_nameCard, showName);
            }

            if (_notifyCard != null)
            {
                UiKit.SetShown(_notifyCard, showNotify);
            }

            if (showPremise && _flow != null)
            {
                PremiseCardModel card = _flow.CurrentCard();
                if (_premiseTitle != null)
                {
                    _premiseTitle.text = card.Title;
                }

                if (_premiseBody != null)
                {
                    _premiseBody.text = card.Body;
                }

                if (_premiseNext != null)
                {
                    _premiseNext.text = card.NextButtonText;
                }

                if (_premisePicture != null)
                {
                    Texture2D? tex = Resources.Load<Texture2D>(card.PictureResourcePath);
                    _premisePicture.style.backgroundImage = tex != null ? new StyleBackground(tex) : StyleKeyword.None;
                }
            }

            if (showName)
            {
                RefreshNameValidation();
            }
        }

        /// <summary>Shows validation and moves the guide from the name field to the enabled confirmation.</summary>
        private void RefreshNameValidation()
        {
            if (_nameError != null)
            {
                _nameError.text = _nameField?.MessageText ?? string.Empty;
            }

            bool canSave = _nameField?.CanSave == true;
            _nameInput?.EnableInClassList(GuideTargetClass, !canSave);
            _nameConfirm?.EnableInClassList(GuideTargetClass, canSave);
            _nameConfirm?.SetEnabled(canSave);
        }
    }
}
