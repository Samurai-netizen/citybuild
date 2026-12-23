#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Maps the rotating sun's directional cookie to fixed terrain coordinates.</summary>
    public readonly struct CloudShadowProjection
    {
        /// <summary>Extra cookie width in world units to cover rooftops and ground beyond a tile edge.</summary>
        private const float CoverageMargin = 12f;

        /// <summary>Cookie width and height in light-space world units.</summary>
        public float Size { get; }

        /// <summary>Center of the map on the light's right and up axes, in world units.</summary>
        public Vector2 Offset { get; }

        /// <summary>World X and Z at the cookie's lower left.</summary>
        public Vector2 GroundOrigin { get; }

        /// <summary>World X and Z displacement from the cookie's left to right.</summary>
        public Vector2 GroundAcross { get; }

        /// <summary>World X and Z displacement from the cookie's bottom to top.</summary>
        public Vector2 GroundUp { get; }

        /// <summary>Stores the light-space cookie bounds and its ground-space sampling axes.</summary>
        private CloudShadowProjection(float size, Vector2 offset, Vector2 center, Vector2 groundAcross, Vector2 groundUp)
        {
            Size = size;
            Offset = offset;
            GroundAcross = groundAcross;
            GroundUp = groundUp;
            GroundOrigin = center - 0.5f * (groundAcross + groundUp);
        }

        /// <summary>Projects the town around its center for a sun above the cloud fade threshold.</summary>
        public static CloudShadowProjection Create(Vector2 mapSize, Vector3 lightPosition, Quaternion lightRotation)
        {
            Vector2 mapCenter = mapSize * 0.5f;
            Vector3 centerFromLight = new Vector3(mapCenter.x, 0f, mapCenter.y) - lightPosition;
            Vector3 right = lightRotation * Vector3.right;
            Vector3 up = lightRotation * Vector3.up;
            Vector3 ray = lightRotation * Vector3.forward;
            // Undo the light-plane projection by following parallel sun rays to Y = 0.
            Vector2 raySlope = new Vector2(ray.x, ray.z) / ray.y;
            float size = mapSize.magnitude + CoverageMargin;
            return new CloudShadowProjection(
                size,
                new Vector2(Vector3.Dot(right, centerFromLight), Vector3.Dot(up, centerFromLight)),
                mapCenter,
                size * AlongGround(right, raySlope),
                size * AlongGround(up, raySlope));
        }

        /// <summary>Projects a light-space axis along the sun rays onto the world XZ plane.</summary>
        private static Vector2 AlongGround(Vector3 axis, Vector2 raySlope)
            => new Vector2(axis.x, axis.z) - raySlope * axis.y;
    }
}
