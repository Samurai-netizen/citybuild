#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Moments;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Moments
{
    /// <summary>
    /// EditMode tests for <see cref="MomentQueue"/> (M1-08 part B): sequential non-overlapping playback,
    /// hard clamping of input-block durations to config limits, and immediate dismissal.
    /// </summary>
    public sealed class MomentQueueTests
    {
        /// <summary>Enqueued moments never overlap and advance sequentially through duration plus gap.</summary>
        [Test]
        public void Enqueue_MultipleMoments_NeverOverlapsAndPlaysSequentially()
        {
            var config = new MomentConfig(
                bannerDurationSeconds: 2.0,
                grandBannerDurationSeconds: 3.0,
                gapBetweenMomentsSeconds: 0.5,
                maxInputBlockSeconds: 0.5,
                grandInputBlockSeconds: 0.35,
                counterTickDurationSeconds: 0.4,
                constructionRiseDurationSeconds: 0.5,
                hapticCooldownSeconds: 0.05,
                fxPoolSize: 32,
                maxFlyTokens: 8);
            var queue = new MomentQueue(config);
            var started = new List<MomentKind>();
            var finished = new List<MomentKind>();
            queue.MomentStarted += item => started.Add(item.Kind);
            queue.MomentFinished += item => finished.Add(item.Kind);

            queue.Enqueue(new MomentItem(MomentKind.BuildingCompleted, "A", "a", 2.0));
            queue.Enqueue(new MomentItem(MomentKind.UpgradeCompleted, "B", "b", 2.0));
            queue.Enqueue(new MomentItem(MomentKind.ResearchCompleted, "C", "c", 2.0));

            Assert.That(queue.TotalEnqueued, Is.EqualTo(3));
            Assert.That(queue.Active, Is.Not.Null);
            Assert.That(queue.Active!.Kind, Is.EqualTo(MomentKind.BuildingCompleted));
            Assert.That(queue.PendingCount, Is.EqualTo(2));
            Assert.That(started, Is.EqualTo(new[] { MomentKind.BuildingCompleted }));

            queue.Tick(2.0);
            Assert.That(queue.Active, Is.Null, "Gap should separate consecutive moments so they never overlap");
            Assert.That(finished, Is.EqualTo(new[] { MomentKind.BuildingCompleted }));
            Assert.That(queue.PendingCount, Is.EqualTo(2));

            queue.Tick(0.5);
            Assert.That(queue.Active, Is.Not.Null);
            Assert.That(queue.Active!.Kind, Is.EqualTo(MomentKind.UpgradeCompleted));
            Assert.That(queue.PendingCount, Is.EqualTo(1));

            queue.Tick(2.0);
            Assert.That(queue.Active, Is.Null);
            queue.Tick(0.5);
            Assert.That(queue.Active, Is.Not.Null);
            Assert.That(queue.Active!.Kind, Is.EqualTo(MomentKind.ResearchCompleted));
            Assert.That(queue.PendingCount, Is.EqualTo(0));

            queue.Tick(2.0);
            Assert.That(queue.Active, Is.Null);
            Assert.That(started, Is.EqualTo(new[]
            {
                MomentKind.BuildingCompleted,
                MomentKind.UpgradeCompleted,
                MomentKind.ResearchCompleted,
            }));
            Assert.That(finished, Is.EqualTo(started));
        }

        /// <summary>Requested input-block duration is clamped to <see cref="MomentConfig.MaxInputBlockSeconds"/>.</summary>
        [Test]
        public void Enqueue_RequestedInputBlockExceedsConfig_ClampsToMaxInputBlockSeconds()
        {
            var config = MomentConfig.Default;
            var queue = new MomentQueue(config);

            queue.Enqueue(new MomentItem(
                MomentKind.CharterEarned,
                "Charter",
                "Earned",
                durationSeconds: 3.0,
                inputBlockSeconds: 5.0,
                isGrand: true));

            Assert.That(queue.IsBlockingInput, Is.True);
            Assert.That(queue.RemainingInputBlockSeconds, Is.EqualTo(config.MaxInputBlockSeconds).Within(0.0001));

            queue.Tick(config.MaxInputBlockSeconds);
            Assert.That(queue.IsBlockingInput, Is.False, "Input block must never exceed config.MaxInputBlockSeconds");
            Assert.That(queue.Active, Is.Not.Null, "Banner should stay visible after input unlocks");

            queue.Tick(3.0);
            Assert.That(queue.Active, Is.Null);
        }

        /// <summary>Dismissing the active moment clears the banner and unlocks input immediately.</summary>
        [Test]
        public void DismissActive_ClearsBannerAndInputBlockImmediately()
        {
            var config = MomentConfig.Default;
            var queue = new MomentQueue(config);
            var finished = new List<MomentKind>();
            queue.MomentFinished += item => finished.Add(item.Kind);

            queue.Enqueue(new MomentItem(MomentKind.LandOpened, "Land", "Open", 3.0, inputBlockSeconds: 0.4, isGrand: true));
            Assert.That(queue.Active, Is.Not.Null);
            Assert.That(queue.IsBlockingInput, Is.True);

            queue.DismissActive();

            Assert.That(queue.Active, Is.Null);
            Assert.That(queue.IsBlockingInput, Is.False);
            Assert.That(finished, Is.EqualTo(new[] { MomentKind.LandOpened }));
        }
    }
}
