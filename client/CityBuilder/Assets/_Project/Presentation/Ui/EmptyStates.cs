#nullable enable

using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// Localized empty-state copy for every screen with a list or grid (M1-10 part B), so no panel ever shows a blank page.
    /// Pure C#; no Unity objects.
    /// </summary>
    public static class EmptyStates
    {
        /// <summary>Empty state for the Chronicle screen when no chapters exist.</summary>
        public static string Chronicle => Loc.Get("empty.chronicle");

        /// <summary>Empty state for the Merchant Orders screen when no orders are waiting.</summary>
        public static string Orders => Loc.Get("empty.orders");

        /// <summary>Empty state for the Build menu when no building types exist.</summary>
        public static string BuildMenu => Loc.Get("empty.build_menu");

        /// <summary>Empty state for the Research screen when no research nodes exist.</summary>
        public static string Research => Loc.Get("empty.research");

        /// <summary>Empty state for the Town decorations tab when the player owns none yet.</summary>
        public static string Decorations => Loc.Get("empty.decorations");

        /// <summary>Empty state for the Inventory / Town ledger when all stores are empty.</summary>
        public static string Inventory => Loc.Get("empty.inventory");
    }
}
