#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>Device vibration with Android vibrator services and Unity's handheld fallback.</summary>
    public sealed class UnityHapticsPlatform : IHapticsPlatform
    {
        /// <inheritdoc />
        public void Vibrate(HapticStrength strength)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (TryVibrateAndroid(strength))
                {
                    return;
                }
            }
            catch (AndroidJavaException)
            {
                // Some Android implementations expose a service that refuses the call.
            }

            // This also keeps Unity's automatic VIBRATE permission declaration in the player manifest.
            Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Uses the device's default vibrator and reports whether a service was available.</summary>
        private static bool TryVibrateAndroid(HapticStrength strength)
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int sdk = version.GetStatic<int>("SDK_INT");
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null)
            {
                return false;
            }

            using var manager = sdk >= 31 ? activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager") : null;
            using var vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator")
                ?? activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null)
            {
                return false;
            }

            if (!vibrator.Call<bool>("hasVibrator"))
            {
                return true;
            }

            long durationMillis = strength switch
            {
                HapticStrength.Light => 35L,
                HapticStrength.Medium => 55L,
                _ => 80L
            };
            if (sdk >= 26)
            {
                using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                using var pulse = effects.CallStatic<AndroidJavaObject>("createOneShot", durationMillis, effects.GetStatic<int>("DEFAULT_AMPLITUDE"));
                vibrator.Call("vibrate", pulse);
            }
            else
            {
                vibrator.Call("vibrate", durationMillis);
            }

            return true;
        }
#endif
    }
}
