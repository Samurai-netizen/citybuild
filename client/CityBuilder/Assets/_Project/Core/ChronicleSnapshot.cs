#nullable enable

using System;
using System.Collections.Generic;

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// The city's Chronicle as one server snapshot sent it (<c>05</c> Snapshot → <c>city.chronicle</c>, M1-04): the open chapter and every goal
    /// of every opened chapter, in content order. It lives beside the engine's city, not in it: the answer carries each goal's progress, not the
    /// counters the engine would need to count it, so the screen shows the server's numbers and display prediction never touches them.
    /// Immutable.
    /// </summary>
    public sealed class ChronicleSnapshot
    {
        /// <summary>Creates the Chronicle; the goals are copied.</summary>
        /// <param name="openChapter">The number of the open chapter; 0 before the first opens.</param>
        /// <param name="goals">Every goal of every opened chapter, in content order.</param>
        /// <exception cref="ArgumentNullException"><paramref name="goals"/> or one of them is null.</exception>
        /// <exception cref="ArgumentException"><paramref name="openChapter"/> is negative.</exception>
        public ChronicleSnapshot(int openChapter, IReadOnlyList<GoalProgress> goals)
        {
            if (openChapter < 0)
            {
                throw new ArgumentException("The open chapter is 0 or more.", nameof(openChapter));
            }

            if (goals == null)
            {
                throw new ArgumentNullException(nameof(goals));
            }

            var copy = new GoalProgress[goals.Count];
            for (int index = 0; index < copy.Length; index++)
            {
                copy[index] = goals[index] ?? throw new ArgumentNullException(nameof(goals), "A goal must not be null.");
            }

            OpenChapter = openChapter;
            Goals = copy;
        }

        /// <summary>The number of the open chapter; 0 before the first opens.</summary>
        public int OpenChapter { get; }

        /// <summary>Every goal of every opened chapter, in content order.</summary>
        public IReadOnlyList<GoalProgress> Goals { get; }

        /// <summary>The goal with the id <paramref name="id"/>, or null when the Chronicle does not list it (its chapter has not opened).</summary>
        /// <param name="id">The goal's id.</param>
        public GoalProgress? Find(CityBuilder.Simulation.GoalId id)
        {
            for (int index = 0; index < Goals.Count; index++)
            {
                if (Goals[index].Id == id)
                {
                    return Goals[index];
                }
            }

            return null;
        }
    }
}
