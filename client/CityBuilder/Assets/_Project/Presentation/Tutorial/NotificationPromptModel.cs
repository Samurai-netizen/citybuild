#nullable enable

using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>
    /// Platform hook for requesting OS notification permission (wired in M1-10 part C, implemented on Android/iOS in M1-11).
    /// </summary>
    public interface INotificationPermissionPrompt
    {
        /// <summary>Requests notification permission from the operating system.</summary>
        void RequestPermission();
    }

    /// <summary>No-op implementation used until M1-11 wires native mobile notifications.</summary>
    public sealed class NullNotificationPermissionPrompt : INotificationPermissionPrompt
    {
        /// <summary>Shared singleton instance.</summary>
        public static NullNotificationPermissionPrompt Instance { get; } = new NullNotificationPermissionPrompt();

        /// <inheritdoc/>
        public void RequestPermission()
        {
        }
    }

    /// <summary>
    /// Decides when to show the one-time notification-permission pre-prompt (M1-10 part C): fires when the player starts their
    /// first long research (&gt; 15 minutes) and has not been asked yet. Pure C#; no Unity objects.
    /// </summary>
    public static class NotificationPromptModel
    {
        /// <summary>Minimum research duration in seconds (15 minutes) that qualifies as a "long research".</summary>
        public const long LongResearchThresholdSeconds = 900;

        /// <summary>Returns whether the one-time notification prompt should appear for <paramref name="city"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="city">Current city state.</param>
        /// <param name="alreadyAsked">Whether the player was already asked (persisted in <c>SettingsModel.NotificationPromptAsked</c>).</param>
        public static bool ShouldPrompt(GameContent content, CityState city, bool alreadyAsked)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (alreadyAsked || city.ActiveResearch == null)
            {
                return false;
            }

            return content.TryGetResearch(city.ActiveResearch.Id, out ResearchDefinition? research)
                && research.DurationSeconds > LongResearchThresholdSeconds;
        }
    }
}
