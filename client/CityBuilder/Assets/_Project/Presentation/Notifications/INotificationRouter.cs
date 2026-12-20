#nullable enable

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Screen-navigation target for tapped notifications (M1-11 part B). Implemented by <c>GameRoot</c> in runtime and
    /// by fakes in EditMode tests.
    /// </summary>
    public interface INotificationRouter
    {
        /// <summary>Opens the Research screen.</summary>
        void OpenResearch();

        /// <summary>Opens the inspector for <paramref name="buildingId"/> when present and still in the city.</summary>
        /// <param name="buildingId">Building id from the notification payload, or null.</param>
        void OpenBuilding(int? buildingId);

        /// <summary>Opens the courier station inspector for <paramref name="buildingId"/> (or the first courier station).</summary>
        /// <param name="buildingId">Optional courier station building id.</param>
        void OpenCouriers(int? buildingId);

        /// <summary>Opens the Orders board screen.</summary>
        void OpenOrders();
    }
}
