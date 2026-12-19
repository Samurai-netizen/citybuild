#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Perceived strength of a haptic feedback pulse (M1-08 part B).
    /// </summary>
    public enum HapticStrength
    {
        /// <summary>Subtle feedback for standard button taps.</summary>
        Light,

        /// <summary>Noticeable feedback for completed constructions or standard moments.</summary>
        Medium,

        /// <summary>Celebratory feedback for grand milestones such as chapters, land, or the Town Charter.</summary>
        Celebration,
    }
}
