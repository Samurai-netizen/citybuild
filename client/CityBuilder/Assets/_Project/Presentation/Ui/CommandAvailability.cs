#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// Whether the player may give the server a command now, and when not, why (M0-55, localized in M1-07). Only
    /// <see cref="ConnectionState.Connected"/> allows one; every other state switches command buttons off and names its reason.
    /// </summary>
    public readonly struct CommandAvailability : IEquatable<CommandAvailability>
    {
        /// <summary>The note of the buttons while the client is starting.</summary>
        public static string ConnectingReason => Loc.Get("conn.avail.connecting");

        /// <summary>The note of the buttons while the server cannot be reached.</summary>
        public static string OfflineReason => Loc.Get("conn.avail.offline");

        /// <summary>The note of the buttons while the server answers with a fault of its own.</summary>
        public static string ServerErrorReason => Loc.Get("conn.avail.server_error");

        /// <summary>The note of the buttons while the server does not accept the login.</summary>
        public static string UnauthorizedReason => Loc.Get("conn.avail.unauthorized");

        /// <summary>The note of the buttons while this game does not fit the server.</summary>
        public static string IncompatibleVersionReason => Loc.Get("conn.avail.incompatible");

        /// <summary>The reason, or null for the default value, which allows commands.</summary>
        private readonly string? _reason;

        /// <summary>Creates the value; use <see cref="For"/>.</summary>
        private CommandAvailability(string reason)
        {
            _reason = reason;
        }

        /// <summary>Whether a command may be sent.</summary>
        public bool IsAllowed => Reason.Length == 0;

        /// <summary>Why no command may be sent; empty when <see cref="IsAllowed"/>.</summary>
        public string Reason => _reason ?? string.Empty;

        /// <summary>The availability that allows a command.</summary>
        public static CommandAvailability Allowed => new CommandAvailability(string.Empty);

        /// <summary>The availability for how the connection stands.</summary>
        public static CommandAvailability For(ConnectionState state)
        {
            switch (state)
            {
                case ConnectionState.Connected:
                    return Allowed;
                case ConnectionState.Connecting:
                    return new CommandAvailability(ConnectingReason);
                case ConnectionState.Offline:
                    return new CommandAvailability(OfflineReason);
                case ConnectionState.Unauthorized:
                    return new CommandAvailability(UnauthorizedReason);
                case ConnectionState.IncompatibleVersion:
                    return new CommandAvailability(IncompatibleVersionReason);
                default:
                    return new CommandAvailability(ServerErrorReason);
            }
        }

        /// <summary>True when both give the same reason (or both allow).</summary>
        public bool Equals(CommandAvailability other)
        {
            return Reason == other.Reason;
        }

        /// <summary>See <see cref="Equals(CommandAvailability)"/>.</summary>
        public override bool Equals(object? obj)
        {
            return obj is CommandAvailability other && Equals(other);
        }

        /// <summary>A hash of the reason, which goes with <see cref="Equals(CommandAvailability)"/>.</summary>
        public override int GetHashCode()
        {
            return Reason.GetHashCode();
        }
    }
}
