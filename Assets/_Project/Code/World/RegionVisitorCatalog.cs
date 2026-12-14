using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Who may be drawn in a region that is not their own</b>: the routines whose days visit another region over
    /// an off-stage <see cref="RegionPassageDef"/>. One asset under <c>Resources</c>, read once by the visitor
    /// director when a region scene loads, so the destination needs no scene edit and no copy of anybody: each
    /// entry is the person's own <see cref="RoutineDef"/>, whose <see cref="NpcDef"/> and build are the very ones
    /// their home region draws.
    ///
    /// <para>Content keeps it whole (RegionVisitContentTests): every routine with a passage visit is listed, and
    /// every listed routine has one.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Region Visitor Catalog", fileName = "RegionVisitors")]
    public sealed class RegionVisitorCatalog : ScriptableObject
    {
        /// <summary>The asset's path under a <c>Resources</c> folder, for <c>Resources.Load</c>.</summary>
        public const string ResourcePath = "RegionVisitors/RegionVisitors";

        [Tooltip("Routines whose days visit another region over a passage. Their people are drawn there, from " +
                 "their own NpcDef and build, while the resolver puts them there.")]
        public RoutineDef[] Routines = System.Array.Empty<RoutineDef>();
    }
}
