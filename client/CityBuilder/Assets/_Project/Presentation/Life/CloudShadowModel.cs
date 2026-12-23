#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Evaluates the drifting cloud shadow layers and their daylight fade.</summary>
    public static class CloudShadowModel
    {
        /// <summary>Returns the two layers' offsets in noise cells at elapsed time in seconds.</summary>
        public static Vector4 DriftAt(double elapsedSeconds) => throw new System.NotImplementedException();

        /// <summary>Returns the fraction of direct light removed at the center of the darkest patches.</summary>
        public static float StrengthAt(float sunElevation) => throw new System.NotImplementedException();
    }
}
