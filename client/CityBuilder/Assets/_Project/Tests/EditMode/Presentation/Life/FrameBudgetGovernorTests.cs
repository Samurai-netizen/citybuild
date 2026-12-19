#nullable enable

using CityBuilder.Client.Presentation.Life;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>EditMode tests for <see cref="FrameBudgetGovernor"/> (M1-08 part C).</summary>
    public sealed class FrameBudgetGovernorTests
    {
        /// <summary>Initial cap equals MaxAmbientFigures and never exceeds it even after many fast frames.</summary>
        [Test]
        public void FastFrames_NeverExceedMaxAmbientFigures()
        {
            var config = new LifeConfig(maxAmbientFigures: 12, minAmbientFigures: 2, fastFramesBeforeStepUp: 5, stepUpAmount: 2);
            var governor = new FrameBudgetGovernor(config);

            Assert.That(governor.CurrentCap, Is.EqualTo(12));
            for (int i = 0; i < 200; i++)
            {
                governor.RecordFrame(0.016f);
            }

            Assert.That(governor.CurrentCap, Is.EqualTo(12));
        }

        /// <summary>Sustained frames slower than the budget step the ambient cap down toward MinAmbientFigures.</summary>
        [Test]
        public void SustainedSlowFrames_StepCapDownToMinimum()
        {
            var config = new LifeConfig(
                maxAmbientFigures: 10,
                minAmbientFigures: 2,
                highFrameThresholdMs: 36f,
                lowFrameThresholdMs: 26f,
                slowFramesBeforeStepDown: 5,
                stepDownAmount: 2);
            var governor = new FrameBudgetGovernor(config);

            for (int i = 0; i < 120; i++)
            {
                governor.RecordFrame(0.050f);
            }

            Assert.That(governor.CurrentCap, Is.EqualTo(2));
        }

        /// <summary>Returning to healthy frames smoothly recovers the cap back up to MaxAmbientFigures.</summary>
        [Test]
        public void RecoveryAfterSlowFrames_StepsCapBackUp()
        {
            var config = new LifeConfig(
                maxAmbientFigures: 10,
                minAmbientFigures: 2,
                highFrameThresholdMs: 36f,
                lowFrameThresholdMs: 26f,
                slowFramesBeforeStepDown: 5,
                fastFramesBeforeStepUp: 5,
                stepDownAmount: 2,
                stepUpAmount: 1);
            var governor = new FrameBudgetGovernor(config);

            for (int i = 0; i < 80; i++)
            {
                governor.RecordFrame(0.050f);
            }

            int reduced = governor.CurrentCap;
            Assert.That(reduced, Is.LessThan(10));

            for (int i = 0; i < 160; i++)
            {
                governor.RecordFrame(0.016f);
            }

            Assert.That(governor.CurrentCap, Is.EqualTo(10));
        }

        /// <summary>Invalid negative or non-finite frame times are ignored safely.</summary>
        [Test]
        public void NonFiniteOrNegativeFrames_AreIgnored()
        {
            var config = new LifeConfig(maxAmbientFigures: 8, minAmbientFigures: 2, slowFramesBeforeStepDown: 2);
            var governor = new FrameBudgetGovernor(config);

            governor.RecordFrame(-1f);
            governor.RecordFrame(float.NaN);
            governor.RecordFrame(float.PositiveInfinity);
            governor.RecordFrame(0f);

            Assert.That(governor.CurrentCap, Is.EqualTo(8));
        }
    }
}
