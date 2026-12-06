#nullable enable

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Orders
{
    /// <summary>
    /// The order board's wiring (M1-05): it joins the city store, the command sender and the <see cref="OrdersScreen"/>, and holds no rule of its
    /// own. The board is rebuilt (<see cref="OrderBoardModel"/>) from the newest snapshot's board, the display city's stores and clock, and the
    /// pending commands whenever one of them changes. A press on Fulfil or Dismiss gives the sender a <c>FulfilOrder</c> or <c>DismissOrder</c>
    /// intent, which the model shows as pending (that card's buttons are off while it is on its way, so a double tap cannot submit twice). The
    /// inspector opens the board for its own Trading Post (<see cref="OpenFor"/>); closing the sheet forgets it. While the connection does not
    /// allow a command every button is off with the reason, and a press that still arrives sends nothing. A refusal is shown as a toast by the
    /// feedback (M0-47). <c>GameRoot</c> creates it once connected and calls <see cref="Dispose"/> when it is destroyed.
    /// </summary>
    public sealed class OrdersFlow : IDisposable
    {
        /// <summary>The game content the words come from.</summary>
        private readonly GameContent _content;

        /// <summary>The way a command reaches the server and the source of the pending state.</summary>
        private readonly CommandSender _sender;

        /// <summary>The city store whose snapshots carry the board.</summary>
        private readonly ClientCityStore _store;

        /// <summary>The screen.</summary>
        private readonly OrdersScreen _screen;

        /// <summary>Ends a command that is still open when the game object goes away.</summary>
        private readonly CancellationToken _cancellationToken;

        /// <summary>The intents on their way, rebuilt from the sender's pending list.</summary>
        private readonly List<CommandIntent> _pending = new List<CommandIntent>();

        /// <summary>The display city (stores and clock), or null to use a copy of the newest snapshot's city.</summary>
        private CityState? _displayCity;

        /// <summary>Whether a command may be sent now; allowed until <see cref="SetCommandAvailability"/> says otherwise.</summary>
        private CommandAvailability _availability = CommandAvailability.Allowed;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Starts listening to the store, the sender and the screen, and shows the store's snapshot if it has one.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="sender">The command sender.</param>
        /// <param name="store">The city store.</param>
        /// <param name="screen">The screen.</param>
        /// <param name="cancellationToken">Cancels a command still open when the game goes away (<c>destroyCancellationToken</c>).</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public OrdersFlow(GameContent content, CommandSender sender, ClientCityStore store, OrdersScreen screen, CancellationToken cancellationToken)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _screen = screen != null ? screen : throw new ArgumentNullException(nameof(screen));
            _cancellationToken = cancellationToken;
            _sender.PendingChanged += Refresh;
            _store.SnapshotChanged += OnSnapshotChanged;
            _screen.FulfilRequested += OnFulfil;
            _screen.DismissRequested += OnDismiss;
            _screen.Closed += OnClosed;
            Refresh();
        }

        /// <summary>The Trading Post the inspector opened the board for, or null for every Trading Post (the Orders button).</summary>
        public int? TradingPostId { get; private set; }

        /// <summary>The display city moved (its clock or its stores): the countdowns and the stores follow it.</summary>
        /// <param name="city">The display city, or null to use the newest snapshot's city.</param>
        public void SetDisplayCity(CityState? city)
        {
            _displayCity = city;
            Refresh();
        }

        /// <summary>The connection changed (M0-55): the buttons follow whether a command may be sent. A command already on its way is not touched.</summary>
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

        /// <summary>Opens the sheet with every card compared with the Trading Post <paramref name="tradingPostId"/> (the inspector's).</summary>
        /// <param name="tradingPostId">The Trading Post's building id.</param>
        public void OpenFor(int tradingPostId)
        {
            if (_disposed)
            {
                return;
            }

            TradingPostId = tradingPostId;
            Refresh();
            _screen.SetOpen(true);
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
                _screen.FulfilRequested -= OnFulfil;
                _screen.DismissRequested -= OnDismiss;
                _screen.Closed -= OnClosed;
            }
        }

        /// <summary>The store took a snapshot: until the display city follows, the snapshot's own city is shown.</summary>
        private void OnSnapshotChanged()
        {
            _displayCity = null;
            Refresh();
        }

        /// <summary>The sheet closed: the next opening from the Orders button compares with every Trading Post.</summary>
        private void OnClosed()
        {
            if (TradingPostId == null)
            {
                return;
            }

            TradingPostId = null;
            Refresh();
        }

        /// <summary>Shows the board for the newest snapshot, the display city, the pending commands and the connection.</summary>
        private void Refresh()
        {
            if (_disposed || _screen == null)
            {
                return;
            }

            CitySnapshot? snapshot = _store.Snapshot;
            CityState? city = _displayCity ?? snapshot?.CopyCity();
            if (city == null)
            {
                return;
            }

            _pending.Clear();
            foreach (PendingCommand command in _sender.Pending)
            {
                _pending.Add(command.Intent);
            }

            _screen.Show(OrderBoardModel.Create(_content, snapshot?.Orders, city, TradingPostId, _pending, _availability));
        }

        /// <summary>Fulfil was pressed: gives the sender the intent and does not wait for it.</summary>
        private void OnFulfil(int? slot, long orderNumber, int tradingPostId)
        {
            if (!_availability.IsAllowed)
            {
                return;
            }

            _ = SendAsync(slot == null ? CommandIntent.FulfilCaravan(tradingPostId, orderNumber) : CommandIntent.FulfilOrder(tradingPostId, slot.Value, orderNumber));
        }

        /// <summary>Dismiss was pressed: gives the sender the intent and does not wait for it.</summary>
        private void OnDismiss(int slot, long orderNumber)
        {
            if (!_availability.IsAllowed)
            {
                return;
            }

            _ = SendAsync(CommandIntent.DismissOrder(slot, orderNumber));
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
