using System.Collections.Generic;

namespace HiddenHarbours.Tools.RigBaking
{
    public static partial class RigCatalog
    {
        /// <summary>
        /// The stepped edge that replaces the keyline (owner 2026-12-03, "remove outlines from everything", after
        /// ADR 0031): <c>_shared/edgeStep.js</c>, the ONE place the rule lives. A rig keeps its silhouette ring's
        /// pixels and asks this helper what colour each one is: the fill beside it one step darker, from the
        /// piece's own palette, stepping further for pale pieces.
        ///
        /// <para>Not a picture rig: no cell, no camera, no facing. It is listed so a rig can name it as a
        /// prerequisite and the bake host loads it first (globalThis.HHEdgeStep). The convention below is the
        /// constructor's required value and means nothing for a helper that never renders.</para>
        /// </summary>
        [RigContribution]
        static IEnumerable<KeyValuePair<string, RigEntry>> EdgeStepHelper() =>
            new RigRegistration
            {
                ["edgeStep"] = new RigEntry($"{RigFolder}/_shared/edgeStep.js", "HHEdgeStep",
                                            AzimuthConvention.CounterClockwise),
            };
    }
}
