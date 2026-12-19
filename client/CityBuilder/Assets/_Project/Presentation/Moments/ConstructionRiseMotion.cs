#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Plays a short spring-rise scale animation when a building finishes constructing or upgrading (M1-08 part B).
    /// Zero allocations during <see cref="Tick"/>.
    /// </summary>
    public sealed class ConstructionRiseMotion
    {
        /// <summary>Active building rise entries.</summary>
        private readonly List<RiseEntry> _active = new List<RiseEntry>();

        /// <summary>Starts or restarts a rise animation on <paramref name="view"/>.</summary>
        /// <param name="view">Completed building view.</param>
        /// <param name="durationSeconds">Animation duration in seconds.</param>
        public void StartRise(BuildingView view, float durationSeconds)
        {
            if (view == null || view.Body == null)
            {
                return;
            }

            float baseY = view.HeightPermille > 0 ? view.HeightPermille / (float)BuildingLooks.FullHeightPermille : 1f;
            float duration = Math.Max(0.1f, durationSeconds);
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Body == view.Body)
                {
                    _active[i] = new RiseEntry(view.Body, baseY, 0f, duration);
                    view.Body.localScale = new Vector3(1f, baseY * 0.15f, 1f);
                    return;
                }
            }

            _active.Add(new RiseEntry(view.Body, baseY, 0f, duration));
            view.Body.localScale = new Vector3(1f, baseY * 0.15f, 1f);
        }

        /// <summary>Advances all active rise animations by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Frame time in seconds.</param>
        public void Tick(float deltaSeconds)
        {
            if (_active.Count == 0 || deltaSeconds <= 0f)
            {
                return;
            }

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                RiseEntry entry = _active[i];
                if (entry.Body == null)
                {
                    _active.RemoveAt(i);
                    continue;
                }

                float elapsed = entry.Elapsed + deltaSeconds;
                if (elapsed >= entry.Duration)
                {
                    entry.Body.localScale = new Vector3(1f, entry.BaseY, 1f);
                    _active.RemoveAt(i);
                    continue;
                }

                float t = elapsed / entry.Duration;
                float factor;
                if (t < 0.7f)
                {
                    float p = t / 0.7f;
                    factor = Mathf.Lerp(0.15f, 1.08f, 1f - (1f - p) * (1f - p));
                }
                else
                {
                    float p = (t - 0.7f) / 0.3f;
                    factor = Mathf.Lerp(1.08f, 1.0f, p);
                }

                entry.Body.localScale = new Vector3(1f, entry.BaseY * factor, 1f);
                _active[i] = new RiseEntry(entry.Body, entry.BaseY, elapsed, entry.Duration);
            }
        }

        /// <summary>Clears all active rise animations.</summary>
        public void Clear()
        {
            _active.Clear();
        }

        /// <summary>Tracks one in-progress building rise animation.</summary>
        private readonly struct RiseEntry
        {
            /// <summary>Creates a rise entry.</summary>
            public RiseEntry(Transform body, float baseY, float elapsed, float duration)
            {
                Body = body;
                BaseY = baseY;
                Elapsed = elapsed;
                Duration = duration;
            }

            /// <summary>Animated building body transform.</summary>
            public Transform Body { get; }

            /// <summary>Target resting Y scale.</summary>
            public float BaseY { get; }

            /// <summary>Elapsed animation time in seconds.</summary>
            public float Elapsed { get; }

            /// <summary>Total animation duration in seconds.</summary>
            public float Duration { get; }
        }
    }
}
