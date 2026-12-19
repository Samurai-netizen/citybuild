#nullable enable

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>Every discrete UI interaction that plays a sound effect (M1-08 part A).</summary>
    public enum UiAudioAction
    {
        /// <summary>Generic button or card tap.</summary>
        Tap,

        /// <summary>Opening a menu sheet or dialog.</summary>
        OpenMenu,

        /// <summary>Closing a menu sheet or dialog.</summary>
        CloseMenu,

        /// <summary>Switching between tabs inside a panel.</summary>
        SwitchTab,

        /// <summary>Refused or failed action.</summary>
        Error,

        /// <summary>Toggling a switch or preference button.</summary>
        Toggle,

        /// <summary>Picking a valid placement tile.</summary>
        PlaceOk,

        /// <summary>Picking an invalid placement tile.</summary>
        PlaceBad,
    }
}
