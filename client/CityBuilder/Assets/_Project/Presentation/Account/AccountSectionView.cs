#nullable enable

using System.Threading;
using CityBuilder.Client.Presentation.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Account
{
    /// <summary>
    /// Thin UI Toolkit section controller for guest account recovery and deletion (M1-12 Part C). Mounts into a container in the Settings
    /// sheet so <c>SettingsScreen</c> and <c>Settings.uxml</c> stay decoupled and conflict-free with other tasks.
    /// </summary>
    public sealed class AccountSectionView
    {
        /// <summary>The account view-model.</summary>
        private readonly AccountModel _model;

        /// <summary>The language provider for confirmation word and labels.</summary>
        private readonly System.Func<Language> _getLanguage;

        /// <summary>Cancellation source for in-flight requests.</summary>
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();

        /// <summary>Displays the one-time recovery code.</summary>
        private readonly Label _codeLabel;

        /// <summary>Input for entering a recovery code on a fresh install.</summary>
        private readonly TextField _restoreField;

        /// <summary>Input for typed delete confirmation.</summary>
        private readonly TextField _deleteConfirmField;

        /// <summary>Status / error feedback label.</summary>
        private readonly Label _statusLabel;

        /// <summary>Button that triggers account deletion once confirmation matches.</summary>
        private readonly Button _deleteButton;

        /// <summary>Creates the UI Toolkit account section and attaches it to <paramref name="parent"/>.</summary>
        /// <param name="parent">Parent container in Settings.</param>
        /// <param name="model">The account view-model.</param>
        /// <param name="getLanguage">Returns the active UI language.</param>
        public AccountSectionView(VisualElement parent, AccountModel model, System.Func<Language> getLanguage)
        {
            _model = model;
            _getLanguage = getLanguage;

            var root = new VisualElement { name = "account-section" };
            var header = new Label(IsRu() ? "Аккаунт и восстановление" : "Account & Recovery") { name = "account-title" };
            root.Add(header);

            var generateBtn = new Button(() => _ = _model.GenerateRecoveryCodeAsync(_cts.Token))
            {
                name = "account-generate-code",
                text = IsRu() ? "Получить код восстановления" : "Get Recovery Code",
            };
            root.Add(generateBtn);

            _codeLabel = new Label(string.Empty) { name = "account-recovery-code" };
            root.Add(_codeLabel);

            var copyBtn = new Button(() =>
            {
                if (!string.IsNullOrEmpty(_model.CurrentRecoveryCode))
                {
                    GUIUtility.systemCopyBuffer = _model.CurrentRecoveryCode;
                }
            })
            {
                name = "account-copy-code",
                text = IsRu() ? "Скопировать код" : "Copy Code",
            };
            root.Add(copyBtn);

            _restoreField = new TextField(IsRu() ? "Код восстановления" : "Recovery Code") { name = "account-restore-input" };
            root.Add(_restoreField);

            var restoreBtn = new Button(() => _ = _model.RestoreTownAsync(_restoreField.value, _cts.Token))
            {
                name = "account-restore-button",
                text = IsRu() ? "Восстановить город" : "Restore Town",
            };
            root.Add(restoreBtn);

            string word = AccountModel.RequiredDeleteWord(_getLanguage());
            _deleteConfirmField = new TextField(IsRu() ? $"Введите «{word}» для удаления" : $"Type \"{word}\" to delete")
            {
                name = "account-delete-input",
            };
            _deleteConfirmField.RegisterValueChangedCallback(_ => Refresh());
            root.Add(_deleteConfirmField);

            _deleteButton = new Button(() => _ = _model.DeleteAccountAsync(_deleteConfirmField.value, _getLanguage(), _cts.Token))
            {
                name = "account-delete-button",
                text = IsRu() ? "Удалить аккаунт" : "Delete Account",
            };
            root.Add(_deleteButton);

            _statusLabel = new Label(string.Empty) { name = "account-status" };
            root.Add(_statusLabel);

            parent.Add(root);
            _model.Changed += Refresh;
            Refresh();
        }

        /// <summary>Updates labels and button enabled states from <see cref="_model"/>.</summary>
        public void Refresh()
        {
            _codeLabel.text = _model.CurrentRecoveryCode ?? string.Empty;
            _deleteButton.SetEnabled(!_model.IsBusy && AccountModel.CanConfirmDelete(_deleteConfirmField.value, _getLanguage()));
            if (!string.IsNullOrEmpty(_model.LastErrorMessage))
            {
                _statusLabel.text = _model.LastErrorMessage;
            }
            else if (_model.DeletionPurgeAfterUtc.HasValue)
            {
                _statusLabel.text = IsRu() ? "Запрос на удаление принят." : "Account deletion requested.";
            }
            else
            {
                _statusLabel.text = string.Empty;
            }
        }

        /// <summary>Cancels any in-flight requests and detaches from model events.</summary>
        public void Dispose()
        {
            _model.Changed -= Refresh;
            _cts.Cancel();
            _cts.Dispose();
        }

        /// <summary>Whether the active language is Russian.</summary>
        private bool IsRu() => _getLanguage() == Language.Ru;
    }
}
