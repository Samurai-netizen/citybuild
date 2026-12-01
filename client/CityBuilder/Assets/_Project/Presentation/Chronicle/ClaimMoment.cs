#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// The claim moment (M1-04): it watches the Chronicle of each new snapshot and, for every goal that shows claimed now and did not before,
    /// runs the effect and the sound hooks once (<see cref="IClaimMomentHooks"/>; placeholders until M1-08). The first Chronicle it sees only
    /// sets what is claimed already, so a claim made in an earlier session plays nothing. Driven by the server's answer, not by the button:
    /// a claim the server refused never plays. Pure code.
    /// </summary>
    public sealed class ClaimMoment
    {
        /// <summary>The hooks the moment runs.</summary>
        private readonly IClaimMomentHooks _hooks;

        /// <summary>The goals known to be claimed.</summary>
        private readonly HashSet<GoalId> _claimed = new HashSet<GoalId>();

        /// <summary>Whether a Chronicle has been seen yet.</summary>
        private bool _seen;

        /// <summary>Creates the moment.</summary>
        /// <param name="hooks">The effect and sound hooks.</param>
        /// <exception cref="ArgumentNullException"><paramref name="hooks"/> is null.</exception>
        public ClaimMoment(IClaimMomentHooks hooks)
        {
            _hooks = hooks ?? throw new ArgumentNullException(nameof(hooks));
        }

        /// <summary>Looks at the Chronicle of a new snapshot and plays the moment for each goal newly claimed, in the snapshot's order.</summary>
        /// <param name="chronicle">The snapshot's Chronicle, or null for an answer without one (then nothing changes).</param>
        public void Observe(ChronicleSnapshot? chronicle)
        {
            if (chronicle == null)
            {
                return;
            }

            bool first = !_seen;
            _seen = true;
            foreach (GoalProgress goal in chronicle.Goals)
            {
                if (goal.IsClaimed && _claimed.Add(goal.Id) && !first)
                {
                    _hooks.PlayEffect(goal.Id);
                    _hooks.PlaySound(goal.Id);
                }
            }
        }
    }
}
