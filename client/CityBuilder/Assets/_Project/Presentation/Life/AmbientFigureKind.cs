#nullable enable

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Cosmetic ambient figure types that bring the town to life (M1-08 part C).</summary>
    public enum AmbientFigureKind
    {
        /// <summary>Townsperson in a tunic and straw hat (<c>villager.fbx</c>).</summary>
        Villager,

        /// <summary>Townswoman with a basket (<c>villager_b.fbx</c>).</summary>
        VillagerB,

        /// <summary>Hen wandering near farms and cottages (<c>hen.fbx</c>).</summary>
        Hen,

        /// <summary>Goat wandering near farms and open grass (<c>goat.fbx</c>).</summary>
        Goat,

        /// <summary>Dog wandering near cottages (<c>dog.fbx</c>).</summary>
        Dog,

        /// <summary>Lightweight procedural bird circling overhead.</summary>
        Bird,
    }

    /// <summary>Resource paths and model identifiers for the five accepted <c>AR-M1-08</c> ambient models.</summary>
    public static class AmbientModelPaths
    {
        /// <summary>Folder under <c>Resources</c> containing the common models.</summary>
        public const string CommonFolder = "Models/common/";

        /// <summary>All five ambient model ids delivered in <c>AR-M1-08</c>.</summary>
        public static readonly string[] AllModelIds =
        {
            "villager",
            "villager_b",
            "hen",
            "goat",
            "dog",
        };

        /// <summary>Returns the <c>Resources</c> path for <paramref name="kind"/>, or null for procedural birds.</summary>
        /// <param name="kind">Ambient figure kind.</param>
        public static string? For(AmbientFigureKind kind)
        {
            switch (kind)
            {
                case AmbientFigureKind.Villager:
                    return CommonFolder + "villager";
                case AmbientFigureKind.VillagerB:
                    return CommonFolder + "villager_b";
                case AmbientFigureKind.Hen:
                    return CommonFolder + "hen";
                case AmbientFigureKind.Goat:
                    return CommonFolder + "goat";
                case AmbientFigureKind.Dog:
                    return CommonFolder + "dog";
                default:
                    return null;
            }
        }
    }
}
