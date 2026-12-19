#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Bridges <see cref="CommandSender"/> outcomes and <see cref="ClientCityStore"/> snapshot diffs into
    /// canonical <see cref="SoundMap"/> SFX ids (M1-08 part A). Suppresses burst completion audio on the initial
    /// snapshot and on welcome-back settlements spanning five minutes or more.
    /// </summary>
    public sealed class AudioEventBridge : IDisposable
    {
        /// <summary>Creates the bridge and subscribes to command and snapshot events.</summary>
        /// <param name="sender">Command sender to observe.</param>
        /// <param name="store">City snapshot store to diff.</param>
        /// <param name="content">Loaded game content (used for land-unlock research and charter checks).</param>
        /// <param name="playSound">Callback invoked with each canonical sound id to play.</param>
        public AudioEventBridge(
            CommandSender sender,
            ClientCityStore store,
            GameContent content,
            Action<string> playSound)
        {
            throw new NotImplementedException();
        }

        /// <summary>Detaches event subscriptions.</summary>
        public void Dispose() => throw new NotImplementedException();
    }
}
