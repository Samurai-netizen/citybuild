#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Observes <see cref="CommandSender"/> outcomes and <see cref="ClientCityStore"/> snapshots to enqueue exactly one
    /// celebration moment per finished event, collapsing welcome-back settlements into one summary (M1-08 part B).
    /// </summary>
    public sealed class MomentDetector : IDisposable
    {
        /// <summary>Creates the detector and begins observing command and snapshot events.</summary>
        /// <param name="sender">Command sender to observe.</param>
        /// <param name="store">City snapshot store to diff.</param>
        /// <param name="content">Loaded game content.</param>
        /// <param name="queue">Queue receiving detected moments.</param>
        /// <param name="timeScale">Real-to-city time multiplier from content.</param>
        public MomentDetector(
            CommandSender sender,
            ClientCityStore store,
            GameContent content,
            MomentQueue queue,
            int timeScale = 1)
        {
            _ = sender ?? throw new ArgumentNullException(nameof(sender));
            _ = store ?? throw new ArgumentNullException(nameof(store));
            _ = content ?? throw new ArgumentNullException(nameof(content));
            _ = queue ?? throw new ArgumentNullException(nameof(queue));
            _ = timeScale;
        }

        /// <summary>Raised when a building finishes constructing (<c>isUpgrade = false</c>) or upgrading (<c>isUpgrade = true</c>).</summary>
        public event Action<int, bool>? BuildingFinished;

        /// <summary>Raised when the player earns currency from a snapshot transition.</summary>
        public event Action<ItemId, long>? RewardEarned;

        /// <summary>Detaches event subscriptions.</summary>
        public void Dispose()
        {
            // Stub for Red phase; implemented in Step 2.
            _ = BuildingFinished;
            _ = RewardEarned;
        }
    }
}
