#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Chronicle
{
    /// <summary>
    /// <see cref="ClaimMoment"/> (M1-04): the effect and sound hooks (placeholders until M1-08) run once for each goal a new snapshot shows
    /// claimed, never for claims the first snapshot already had, never twice for the same claim.
    /// </summary>
    public sealed class ClaimMomentTests
    {
        /// <summary>The real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>The hooks that record what ran.</summary>
        private RecordingHooks _hooks = null!;

        /// <summary>The moment under test.</summary>
        private ClaimMoment _moment = null!;

        /// <summary>Before each test: the content, the hooks and the moment.</summary>
        [SetUp]
        public void Create()
        {
            _content = Content();
            _hooks = new RecordingHooks();
            _moment = new ClaimMoment(_hooks);
        }

        /// <summary>The first snapshot only sets what is claimed already: a claim from an earlier session plays nothing.</summary>
        [Test]
        public void Observe_TheFirstSnapshot_PlaysNothing()
        {
            _moment.Observe(Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30, 31)));

            Assert.That(_hooks.Calls, Is.Empty);
        }

        /// <summary>A goal claimed in a later snapshot plays the effect and the sound once each.</summary>
        [Test]
        public void Observe_ANewClaim_PlaysTheEffectAndTheSoundOnce()
        {
            _moment.Observe(Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30)));

            _moment.Observe(Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30, 42)));
            _moment.Observe(Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30, 42)));

            Assert.That(_hooks.Calls, Is.EqualTo(new[] { "effect c1_cottage", "sound c1_cottage" }));
        }

        /// <summary>Two goals claimed between two snapshots each play once, in the snapshot's order.</summary>
        [Test]
        public void Observe_TwoNewClaims_PlayEachOnce()
        {
            _moment.Observe(Snapshot(_content, 1));

            _moment.Observe(Snapshot(_content, 1, Goal("c1_name_town", 1, 1, 1, 5, 50), Goal("c1_cottage", 1, 1, 1, 30, 50)));

            Assert.That(_hooks.Calls, Is.EqualTo(new[] { "effect c1_name_town", "sound c1_name_town", "effect c1_cottage", "sound c1_cottage" }));
        }

        /// <summary>A snapshot without a Chronicle changes nothing and plays nothing.</summary>
        [Test]
        public void Observe_NoChronicle_PlaysNothing()
        {
            _moment.Observe(null);
            _moment.Observe(Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30, 31)));

            Assert.That(_hooks.Calls, Is.Empty);
        }

        /// <summary>Hooks that write down each call as <c>effect id</c> or <c>sound id</c>.</summary>
        private sealed class RecordingHooks : IClaimMomentHooks
        {
            /// <summary>The calls in order.</summary>
            public List<string> Calls { get; } = new List<string>();

            /// <inheritdoc/>
            public void PlayEffect(GoalId goal)
            {
                Calls.Add("effect " + goal.Value);
            }

            /// <inheritdoc/>
            public void PlaySound(GoalId goal)
            {
                Calls.Add("sound " + goal.Value);
            }
        }
    }
}
