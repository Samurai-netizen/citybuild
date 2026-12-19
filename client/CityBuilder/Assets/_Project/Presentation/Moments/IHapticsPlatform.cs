#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Platform abstraction for triggering device vibration/haptics (M1-08 part B).
    /// </summary>
    public interface IHapticsPlatform
    {
        /// <summary>Plays a single haptic pulse of the specified strength.</summary>
        /// <param name="strength">Requested pulse strength.</param>
        void Vibrate(HapticStrength strength);
    }
}
