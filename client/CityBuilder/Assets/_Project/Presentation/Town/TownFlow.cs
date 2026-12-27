#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Research;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Town
{
    /// <summary>
    /// The town dialog's wiring (M1-06): each question opens the <see cref="TownDialog"/> from its view-model (<see cref="DemolishConfirmation"/>,
    /// <see cref="CancelResearchConfirmation"/>, <see cref="DecorationsTabModel.TryPutAway"/>, <see cref="TownNameFieldModel"/>) over the
    /// displayed city, and its main action sends the command; success closes the dialog, a refusal leaves it open (the toast says why). It holds
    /// no rule of its own. <c>GameRoot</c> creates it and calls <see cref="Dispose"/> when it is destroyed.
    /// </summary>
    public sealed class TownFlow : IDisposable
    {
        /// <summary>The game content the words come from.</summary>
        private readonly GameContent _content;

        /// <summary>The dialog.</summary>
        private readonly TownDialog _dialog;

        /// <summary>Sends the commands.</summary>
        private readonly CommandSender _sender;

        /// <summary>Ends a command that is still open when the game object goes away.</summary>
        private readonly CancellationToken _cancellationToken;

        /// <summary>The latest displayed city, or null before the first <see cref="Update"/>.</summary>
        private CityState? _city;

        /// <summary>The command of the open question, or null (none open, or a refusal, or the name field).</summary>
        private CommandIntent? _intent;

        /// <summary>The name field's model while the name dialog is open, else null.</summary>
        private TownNameFieldModel? _field;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Starts listening to the dialog.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TownFlow(GameContent content, TownDialog dialog, CommandSender sender, CancellationToken cancellationToken)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _dialog = dialog != null ? dialog : throw new ArgumentNullException(nameof(dialog));
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _cancellationToken = cancellationToken;
            _dialog.ConfirmRequested += OnConfirm;
            _dialog.FieldChanged += OnFieldChanged;
        }

        /// <summary>The displayed city changed: the next question is asked about it.</summary>
        /// <param name="city">The displayed city.</param>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Update(CityState city)
        {
            _city = city ?? throw new ArgumentNullException(nameof(city));
        }

        /// <summary>Asks whether to demolish building <paramref name="buildingId"/>: its refund and the goods lost, or why it can't go.</summary>
        public void AskDemolish(int buildingId)
        {
            if (_disposed || _city == null)
            {
                return;
            }

            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, _city, buildingId);
            string text = confirmation.CanDemolish
                ? confirmation.RefundText + (confirmation.LossText.Length > 0 ? "\n" + confirmation.LossText : string.Empty)
                : string.Empty;
            Ask(confirmation.TitleText, text, confirmation.RefusalText, confirmation.CanDemolish ? Loc.Get("inspector.demolish") : null, confirmation.Intent);
        }

        /// <summary>Asks whether to cancel the running research and shows its refund; does nothing when none runs.</summary>
        public void AskCancelResearch()
        {
            CancelResearchConfirmation? confirmation = _disposed || _city == null ? null : CancelResearchConfirmation.Create(_content, _city);
            if (confirmation != null)
            {
                Ask(confirmation.TitleText, confirmation.RefundText, string.Empty, Loc.Get("research.cancel"), confirmation.Intent);
            }
        }

        /// <summary>Asks whether to put away the decoration on <paramref name="tile"/>; does nothing when none stands there.</summary>
        /// <returns>True when a decoration stands there and the question was asked.</returns>
        public bool AskPutAway(GridCoordinate tile)
        {
            if (_disposed || _city == null || !DecorationsTabModel.TryPutAway(_content, _city, tile, out string name, out CommandIntent? intent))
            {
                return false;
            }

            Ask(name, Loc.Get("deco.put_away_message"), string.Empty, Loc.Get("deco.put_away"), intent);
            return true;
        }

        /// <summary>Opens the name field with the town's name.</summary>
        public void AskRename()
        {
            if (_disposed || _city == null)
            {
                return;
            }

            var field = new TownNameFieldModel(_content, _city);
            _field = field;
            _intent = null;
            _dialog.ShowNameField("Name your town", field.Text, field.MessageText, field.CanSave);
        }

        /// <summary>Stops listening. Safe to call twice.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _dialog.ConfirmRequested -= OnConfirm;
            _dialog.FieldChanged -= OnFieldChanged;
        }

        /// <summary>Opens a question; <paramref name="confirmText"/> null offers only Close.</summary>
        private void Ask(string title, string text, string note, string? confirmText, CommandIntent? intent)
        {
            _field = null;
            _intent = intent;
            _dialog.ShowQuestion(title, text, note, confirmText);
        }

        /// <summary>The player typed in the name field: the note and Save follow the rules.</summary>
        private void OnFieldChanged(string text)
        {
            if (_disposed || _field == null)
            {
                return;
            }

            _field.SetText(text);
            _dialog.SetNote(_field.MessageText, _field.CanSave);
        }

        /// <summary>The main action was pressed: send the open question's command.</summary>
        private void OnConfirm()
        {
            if (_disposed)
            {
                return;
            }

            CommandIntent? intent = _intent;
            if (_field != null && !_field.TryConfirm(out intent))
            {
                return;
            }

            if (intent != null)
            {
                _ = SendAsync(intent);
            }
        }

        /// <summary>Sends <paramref name="intent"/>, closes the dialog on success and turns the button on again after the answer.</summary>
        private async Task SendAsync(CommandIntent intent)
        {
            _dialog.SetBusy(true);
            try
            {
                CommandOutcome outcome = await _sender.SendAsync(intent, _cancellationToken);
                if (!_disposed && outcome.IsSuccess)
                {
                    _dialog.Dismiss();
                }
            }
            catch (OperationCanceledException)
            {
                // The game object went away; the flow is disposed with it.
            }
            catch (Exception exception)
            {
                ClientLog.Exception(exception);
            }
            finally
            {
                if (!_disposed)
                {
                    _dialog.SetBusy(false);
                }
            }
        }
    }
}
