#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Central mapping from UI actions, game events, commands, Era I producer buildings, and time-of-day periods
    /// to the canonical <c>AR-M1-08</c> audio clip identifiers (M1-08 part A).
    /// </summary>
    public static class SoundMap
    {
        /// <summary>Ambience clip id played when the camera is near river water.</summary>
        public const string RiverAmbienceId = "amb_river";

        /// <summary>Every canonical audio clip identifier defined in <c>AR-M1-08</c>.</summary>
        public static IReadOnlyCollection<string> AllSoundIds => throw new NotImplementedException();

        /// <summary>Returns the sound id for a UI action.</summary>
        /// <param name="action">The UI interaction.</param>
        public static string ForUi(UiAudioAction action) => throw new NotImplementedException();

        /// <summary>Returns the sound id for a game event kind.</summary>
        /// <param name="kind">The event kind.</param>
        public static string ForEvent(AudioEventKind kind) => throw new NotImplementedException();

        /// <summary>Returns the sound id played when a command of <paramref name="kind"/> succeeds.</summary>
        /// <param name="kind">The succeeded command kind.</param>
        public static string ForCommandSuccess(CommandKind kind) => throw new NotImplementedException();

        /// <summary>Tries to resolve the ambient work sound id for a producer building type.</summary>
        /// <param name="typeId">The building type identifier.</param>
        /// <param name="soundId">The mapped sound id when found.</param>
        public static bool TryForProducer(BuildingTypeId typeId, out string soundId) => throw new NotImplementedException();

        /// <summary>Returns the music loop id for <paramref name="band"/>.</summary>
        /// <param name="band">The time-of-day band.</param>
        /// <param name="alternateDay">When true during <see cref="TimeOfDayBand.Day"/>, picks the secondary day track.</param>
        public static string ForMusic(TimeOfDayBand band, bool alternateDay = false) => throw new NotImplementedException();

        /// <summary>Returns the ambience loop id for <paramref name="band"/>.</summary>
        /// <param name="band">The time-of-day band.</param>
        public static string ForAmbience(TimeOfDayBand band) => throw new NotImplementedException();
    }
}
