#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// Reads from the command sender which goal's claim is still on its way to the server (M1-04), so the Chronicle switches that Claim button
    /// off. Never stored: the sender stays the one place that knows what is pending.
    /// </summary>
    public static class ChroniclePending
    {
        /// <summary>The goal id of the newest <c>ClaimGoalReward</c> in the sender's list, or null when none is on its way.</summary>
        /// <param name="pending">The sender's pending commands, oldest first.</param>
        /// <exception cref="ArgumentNullException"><paramref name="pending"/> is null.</exception>
        public static string? From(IReadOnlyList<PendingCommand> pending)
        {
            if (pending == null)
            {
                throw new ArgumentNullException(nameof(pending));
            }

            string? id = null;
            for (int index = 0; index < pending.Count; index++)
            {
                CommandIntent intent = pending[index].Intent;
                if (intent.Kind == CommandKind.ClaimGoalReward)
                {
                    id = intent.ContentId;
                }
            }

            return id;
        }
    }
}
