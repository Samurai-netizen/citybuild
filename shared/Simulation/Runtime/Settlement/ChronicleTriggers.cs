#nullable enable
using System;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// What changed in a pass of <see cref="Simulator.Advance"/>, so the Chronicle checks only the goals a change can meet (<c>04</c> section
    /// 12: <c>Advance</c> stays light over many passes). The first pass of every advance checks everything: mutations (roads, routes, a
    /// name, the counters) happen only between advances.
    /// </summary>
    [Flags]
    internal enum ChronicleTriggers
    {
        /// <summary>Nothing that a goal reads changed.</summary>
        None = 0,

        /// <summary>A cycle completed: produced goals.</summary>
        Produced = 1,

        /// <summary>A construction or an upgrade completed: building goals.</summary>
        Buildings = 2,

        /// <summary>A research completed: research goals, and building goals (the era may have changed).</summary>
        Research = 4,

        /// <summary>A player mutation may have changed roads, routes, the town name or fulfilled orders.</summary>
        Mutation = 8,

        /// <summary>A pantry received or used a supply good.</summary>
        Pantry = 16,

        /// <summary>A survey crew found a tile.</summary>
        Survey = 32,

        /// <summary>Everything: the first pass of an advance.</summary>
        All = Produced | Buildings | Research | Mutation | Pantry | Survey,
    }
}
