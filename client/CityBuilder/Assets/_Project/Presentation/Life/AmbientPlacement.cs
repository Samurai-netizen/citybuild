#nullable enable

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>One planned ambient figure placement in tile coordinates (M1-08 part C).</summary>
    public readonly struct AmbientPlacement
    {
        /// <summary>Creates an ambient figure placement.</summary>
        /// <param name="kind">Figure kind.</param>
        /// <param name="anchorX">Anchor X coordinate in tile units.</param>
        /// <param name="anchorZ">Anchor Z coordinate in tile units.</param>
        /// <param name="seed">Deterministic per-figure phase/wander seed.</param>
        public AmbientPlacement(AmbientFigureKind kind, float anchorX, float anchorZ, int seed)
        {
            Kind = kind;
            AnchorX = anchorX;
            AnchorZ = anchorZ;
            Seed = seed;
        }

        /// <summary>Ambient figure kind.</summary>
        public AmbientFigureKind Kind { get; }

        /// <summary>Anchor X position in tile units.</summary>
        public float AnchorX { get; }

        /// <summary>Anchor Z position in tile units.</summary>
        public float AnchorZ { get; }

        /// <summary>Deterministic seed for wander timing and offsets.</summary>
        public int Seed { get; }
    }
}
