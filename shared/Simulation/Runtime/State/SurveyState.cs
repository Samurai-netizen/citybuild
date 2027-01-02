#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.State
{
    /// <summary>The city's single survey office queue and the tiles permanently discovered by the city.</summary>
    public sealed class SurveyState
    {
        /// <summary>Fast membership lookup and stable enumeration for snapshots.</summary>
        private readonly List<SurveyTile> _discovered = new List<SurveyTile>();

        /// <summary>Orders discoveries by column and then row.</summary>
        private static readonly IComparer<SurveyTile> _tileOrder = Comparer<SurveyTile>.Create(
            (left, right) => left.X == right.X ? left.Y.CompareTo(right.Y) : left.X.CompareTo(right.X));

        /// <summary>The active tile followed by pending tiles, in the player's order.</summary>
        private readonly List<SurveyTile> _queue = new List<SurveyTile>();

        /// <summary>Restores discovery data from a persisted city or an authoritative snapshot.</summary>
        /// <param name="discovered">Tiles the city has opened.</param>
        /// <param name="queue">The active tile and pending tiles in order.</param>
        /// <param name="workDone">Whole worker-seconds earned on the active tile.</param>
        /// <param name="workFraction">Fractional worker-second earned on the active tile, in thousandths.</param>
        public SurveyState(IEnumerable<SurveyTile>? discovered = null, IEnumerable<SurveyTile>? queue = null, int workDone = 0, int workFraction = 0)
        {
            _discovered.AddRange(discovered ?? Array.Empty<SurveyTile>());
            _discovered.Sort(_tileOrder);
            for (int index = 0; index < _discovered.Count; index++)
            {
                SurveyTile tile = _discovered[index];
                if (tile.X < 0 || tile.Y < 0 || (index > 0 && tile == _discovered[index - 1]))
                {
                    throw new ArgumentException("Discovery coordinates must be nonnegative and unique.", nameof(discovered));
                }
            }

            Discovered = _discovered.AsReadOnly();

            var queued = new HashSet<SurveyTile>();
            foreach (SurveyTile tile in queue ?? Array.Empty<SurveyTile>())
            {
                if (tile.X < 0 || tile.Y < 0 || Contains(tile.X, tile.Y) || !queued.Add(tile))
                {
                    throw new ArgumentException("Survey queue coordinates must be nonnegative, undiscovered and unique.", nameof(queue));
                }

                _queue.Add(tile);
            }

            if (workDone < 0 || workFraction < 0 || workFraction >= IntegerMath.PermilleScale
                || (_queue.Count == 0 && (workDone != 0 || workFraction != 0)))
            {
                throw new ArgumentOutOfRangeException(nameof(workDone));
            }

            WorkDone = workDone;
            WorkFraction = workFraction;
            Queue = _queue.AsReadOnly();
        }

        /// <summary>Discovered tiles sorted by column, then row.</summary>
        public IReadOnlyList<SurveyTile> Discovered { get; }

        /// <summary>Tiles in the order they will be worked on.</summary>
        public IReadOnlyList<SurveyTile> Queue { get; }

        /// <summary>Whole worker-seconds already spent on the current tile.</summary>
        public int WorkDone { get; private set; }

        /// <summary>Additional survey work earned on the current tile, in thousandths of a worker-second.</summary>
        public int WorkFraction { get; private set; }

        /// <summary>Exact work outstanding on the active tile, in thousandths of a worker-second.</summary>
        internal long RemainingMilli(int requiredWork) => checked((requiredWork - (long)WorkDone) * IntegerMath.PermilleScale - WorkFraction);

        /// <summary>Tests whether a tile has already been discovered by this city.</summary>
        public bool Contains(int x, int y) => _discovered.BinarySearch(new SurveyTile(x, y), _tileOrder) >= 0;

        /// <summary>Replaces the queue, preserving work only if the active tile stays first.</summary>
        internal void SetQueue(IReadOnlyList<SurveyTile> tiles)
        {
            if (_queue.Count == 0 || tiles.Count == 0 || _queue[0] != tiles[0])
            {
                WorkDone = 0;
                WorkFraction = 0;
            }

            var replacement = new List<SurveyTile>(tiles);
            _queue.Clear();
            _queue.AddRange(replacement);
        }

        /// <summary>Accrues thousandths of a worker-second or uncovers the active tile.</summary>
        internal void AddWork(long workMilli, int requiredWork)
        {
            if (workMilli < RemainingMilli(requiredWork))
            {
                long whole = Math.DivRem(checked(WorkFraction + workMilli), IntegerMath.PermilleScale, out long fraction);
                WorkDone = checked(WorkDone + (int)whole);
                WorkFraction = (int)fraction;
                return;
            }

            SurveyTile tile = _queue[0];
            _discovered.Insert(~_discovered.BinarySearch(tile, _tileOrder), tile);
            _queue.RemoveAt(0);
            WorkDone = 0;
            WorkFraction = 0;
        }
    }
}
