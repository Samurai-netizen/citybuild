#nullable enable

using System;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// The Chronicle's wiring (M1-04): it joins the city store, the command sender and the <see cref="ChronicleScreen"/>, and holds no rule of
    /// its own. The sheet and the tracker are rebuilt from the newest snapshot's Chronicle whenever the store takes a snapshot or the sender's
    /// pending list changes; the Chronicle comes only from the server, so display prediction never moves it. A press on Claim gives the sender
    /// a <c>ClaimGoalReward</c> intent, which the model shows as pending (that Claim button is off while it is on its way, so a double tap
    /// cannot submit twice). Each new snapshot goes to the <see cref="ClaimMoment"/>, which plays the claim's effect and sound once per goal the
    /// server shows claimed. While the connection does not allow a command (<see cref="SetCommandAvailability"/>) every Claim is off with the
    /// reason, and a press that still arrives sends nothing. A refusal is shown as a toast by the feedback (M0-47). <c>GameRoot</c> creates it
    /// once connected and calls <see cref="Dispose"/> when it is destroyed.
    /// </summary>
    public sealed class ChronicleFlow : IDisposable
    {
        /// <summary>The game content the words come from.</summary>
        private readonly GameContent _content;

        /// <summary>The way a command reaches the server and the source of the pending state.</summary>
        private readonly CommandSender _sender;

        /// <summary>The city store whose snapshots carry the Chronicle.</summary>
        private readonly ClientCityStore _store;

        /// <summary>The screen.</summary>
        private readonly ChronicleScreen _screen;

        /// <summary>Plays the claim moment for each goal a new snapshot shows claimed.</summary>
        private readonly ClaimMoment _moment;

        /// <summary>Ends a command that is still open when the game object goes away.</summary>
        private readonly CancellationToken _cancellationToken;

        /// <summary>Whether a command may be sent now; allowed until <see cref="SetCommandAvailability"/> says otherwise.</summary>
        private CommandAvailability _availability = CommandAvailability.Allowed;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Starts listening to the store, the sender and the screen, and shows the store's snapshot if it has one.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="sender">The command sender.</param>
        /// <param name="store">The city store.</param>
        /// <param name="screen">The screen.</param>
        /// <param name="hooks">The claim moment's effect and sound (<see cref="PlaceholderClaimHooks"/> until M1-08).</param>
        /// <param name="cancellationToken">Cancels a command still open when the game goes away (<c>destroyCancellationToken</c>).</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ChronicleFlow(GameContent content, CommandSender sender, ClientCityStore store, ChronicleScreen screen, IClaimMomentHooks hooks, CancellationToken cancellationToken)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _screen = screen != null ? screen : throw new ArgumentNullException(nameof(screen));
            _moment = new ClaimMoment(hooks ?? throw new ArgumentNullException(nameof(hooks)));
            _cancellationToken = cancellationToken;
            _sender.PendingChanged += Refresh;
            _store.SnapshotChanged += OnSnapshotChanged;
            _screen.ClaimRequested += OnClaim;
            OnSnapshotChanged();
        }

        /// <summary>The connection changed (M0-55): the Claim buttons follow whether a command may be sent. A claim already on its way is not touched.</summary>
        /// <param name="availability">Whether a command may be sent now.</param>
        public void SetCommandAvailability(CommandAvailability availability)
        {
            if (_availability.Equals(availability))
            {
                return;
            }

            _availability = availability;
            Refresh();
        }

        /// <summary>Closes the sheet because another menu opened (<see cref="MenuGroup"/>). Safe when it is closed already.</summary>
        public void Close()
        {
            if (!_disposed)
            {
                _screen.SetOpen(false);
            }
        }

        /// <summary>Stops listening to everything it listened to. Safe to call twice.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _sender.PendingChanged -= Refresh;
            _store.SnapshotChanged -= OnSnapshotChanged;
            if (_screen != null)
            {
                _screen.ClaimRequested -= OnClaim;
            }
        }

        /// <summary>The store took a snapshot: the claim moment looks at its Chronicle, then the screen follows it.</summary>
        private void OnSnapshotChanged()
        {
            if (_disposed)
            {
                return;
            }

            _moment.Observe(_store.Snapshot?.Chronicle);
            Refresh();
        }

        /// <summary>Shows the sheet and the tracker for the newest snapshot and the pending claim.</summary>
        private void Refresh()
        {
            if (_disposed || _screen == null)
            {
                return;
            }

            ChronicleSnapshot? chronicle = _store.Snapshot?.Chronicle;
            _screen.Show(ChronicleScreenModel.Create(_content, chronicle, ChroniclePending.From(_sender.Pending), _availability));
            _screen.ShowTracker(ChronicleTrackerModel.Create(_content, chronicle));
        }

        /// <summary>Claim was pressed on the goal <paramref name="goalId"/>: gives the sender the intent and does not wait for it.</summary>
        private void OnClaim(string goalId)
        {
            if (!_availability.IsAllowed)
            {
                return;
            }

            _ = SendAsync(CommandIntent.ClaimGoalReward(goalId));
        }

        /// <summary>Waits for the sender and ignores a cancel; logs anything else, so an un-awaited task never hides a fault.</summary>
        private async Task SendAsync(CommandIntent intent)
        {
            try
            {
                await _sender.SendAsync(intent, _cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The game is closing: nothing to show.
            }
            catch (Exception exception)
            {
                ClientLog.Exception(exception);
            }
        }
    }
}
