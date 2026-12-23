#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Maps the rotating sun's directional cookie to fixed terrain coordinates.</summary>
    public readonly struct CloudShadowProjection
    {
        /// <summary>Cookie width and height in light-space world units.</summary>
        public float Size => throw new System.NotImplementedException();

        /// <summary>Center of the map on the light's right and up axes, in world units.</summary>
        public Vector2 Offset => throw new System.NotImplementedException();

        /// <summary>World X and Z at the cookie's lower left.</summary>
        public Vector2 GroundOrigin => throw new System.NotImplementedException();

        /// <summary>World X and Z displacement from the cookie's left to right.</summary>
        public Vector2 GroundAcross => throw new System.NotImplementedException();

        /// <summary>World X and Z displacement from the cookie's bottom to top.</summary>
        public Vector2 GroundUp => throw new System.NotImplementedException();

        /// <summary>Projects the town around its center for a sun above the cloud fade threshold.</summary>
        public static CloudShadowProjection Create(Vector2 mapSize, Vector3 lightPosition, Quaternion lightRotation)
            => throw new System.NotImplementedException();
    }
}
