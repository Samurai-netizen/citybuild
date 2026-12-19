#nullable enable

using CityBuilder.Client.Presentation.Moments;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Moments
{
    /// <summary>
    /// EditMode tests for <see cref="CounterTicker"/> (M1-08 part B): smooth upward/downward integer interpolation
    /// without overshoot and clean completion.
    /// </summary>
    public sealed class CounterTickerTests
    {
        /// <summary>Ticks smoothly from 100 to 250 without overshooting and stops cleanly at target.</summary>
        [Test]
        public void SetTarget_Upward_InterpolatesWithoutOvershoot()
        {
            var ticker = new CounterTicker(durationSeconds: 0.5);
            ticker.SetImmediate(100);

            ticker.SetTarget(250);
            Assert.That(ticker.IsAnimating, Is.True);
            Assert.That(ticker.Current, Is.EqualTo(100));

            ticker.Tick(0.25);
            Assert.That(ticker.Current, Is.GreaterThan(100).And.LessThan(250));
            Assert.That(ticker.IsAnimating, Is.True);

            ticker.Tick(0.25);
            Assert.That(ticker.Current, Is.EqualTo(250));
            Assert.That(ticker.IsAnimating, Is.False);
        }

        /// <summary>Ticks smoothly downward from 500 to 300 without dropping below target.</summary>
        [Test]
        public void SetTarget_Downward_InterpolatesCleanly()
        {
            var ticker = new CounterTicker(durationSeconds: 0.4);
            ticker.SetImmediate(500);

            ticker.SetTarget(300);
            ticker.Tick(0.2);
            Assert.That(ticker.Current, Is.LessThan(500).And.GreaterThan(300));

            ticker.Tick(0.5);
            Assert.That(ticker.Current, Is.EqualTo(300));
            Assert.That(ticker.IsAnimating, Is.False);
        }
    }
}
