#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Mobile vibration implementation of <see cref="IHapticsPlatform"/> (M1-08 part B).
    /// No-ops safely inside the Editor and on desktop platforms.
    /// </summary>
    public sealed class UnityHapticsPlatform : IHapticsPlatform
    {
        /// <inheritdoc />
        public void Vibrate(HapticStrength strength)
        {
            _ = strength;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
