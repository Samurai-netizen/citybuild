#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.State
{
    /// <summary>The city's single survey office queue and the tiles permanently discovered by the city.</summary>
    public sealed class SurveyState
    {
        /// <summary>Fast membership lookup and stable enumeration for snapshots.</summary>
        private readonly SortedSet<SurveyTile> _discovered = new SortedSet<SurveyTile>(
            Comparer<SurveyTile>.Create((left, right) => left.X == right.X ? left.Y.CompareTo(right.Y) : left.X.CompareTo(right.X)));

        /// <summary>The active tile followed by pending tiles, in the player's order.</summary>
        private readonly List<SurveyTile> _queue = new List<SurveyTile>();

        /// <summary>Restores discovery data from a persisted city or an authoritative snapshot.</summary>
        public SurveyState(IEnumerable<SurveyTile>? discovered = null, IEnumerable<SurveyTile>? queue = null, int workDone = 0)
        {
            foreach (SurveyTile tile in discovered ?? Array.Empty<SurveyTile>())
            {
                if (tile.X < 0 || tile.Y < 0 || !_discovered.Add(tile))
                {
                    throw new ArgumentException("Discovery coordinates must be nonnegative and unique.", nameof(discovered));
                }
            }

            var queued = new HashSet<SurveyTile>();
            foreach (SurveyTile tile in queue ?? Array.Empty<SurveyTile>())
            {
                if (tile.X < 0 || tile.Y < 0 || _discovered.Contains(tile) || !queued.Add(tile))
                {
                    throw new ArgumentException("Survey queue coordinates must be nonnegative, undiscovered and unique.", nameof(queue));
                }

                _queue.Add(tile);
            }

            if (workDone < 0 || (_queue.Count == 0 && workDone != 0))
            {
                throw new ArgumentOutOfRangeException(nameof(workDone));
            }

            WorkDone = workDone;
            Queue = _queue.AsReadOnly();
        }

        /// <summary>Discovered tiles sorted by column, then row.</summary>
        public IReadOnlyCollection<SurveyTile> Discovered => _discovered;

        /// <summary>Tiles in the order they will be worked on.</summary>
        public IReadOnlyList<SurveyTile> Queue { get; }

        /// <summary>Worker-seconds already spent on the current tile.</summary>
        public int WorkDone { get; private set; }

        /// <summary>Tests whether a tile has already been discovered by this city.</summary>
        public bool Contains(int x, int y) => _discovered.Contains(new SurveyTile(x, y));

        /// <summary>Replaces the queue, preserving work only if the active tile stays first.</summary>
        internal void SetQueue(IReadOnlyList<SurveyTile> tiles)
        {
            if (_queue.Count == 0 || tiles.Count == 0 || _queue[0] != tiles[0])
            {
                WorkDone = 0;
            }

            var replacement = new List<SurveyTile>(tiles);
            _queue.Clear();
            _queue.AddRange(replacement);
        }

        /// <summary>Accrues worker-seconds or uncovers the active tile.</summary>
        internal void AddWork(long work, int requiredWork)
        {
            if (work < requiredWork - WorkDone)
            {
                WorkDone += (int)work;
                return;
            }

            _discovered.Add(_queue[0]);
            _queue.RemoveAt(0);
            WorkDone = 0;
        }
    }
}
