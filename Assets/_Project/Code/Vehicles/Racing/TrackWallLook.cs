using System;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>The low edges put up round a track for a race: straw bales where it bends, stakes and boards where it does not.</summary>
    [Serializable]
    public struct TrackWallLook
    {
        [Tooltip("Off: no edges are ever put up.")]
        public bool Stand;
        [Tooltip("How far outside the worn dirt they stand.")]
        [Min(0f)] public float OffMetres;
        [Tooltip("Bends tighter than this get bales.")]
        [Min(0f)] public float BalesBelowRadiusMetres;
        [Tooltip("Length, width and height.")]
        public Vector3 BaleMetres;
        [Min(0.3f)] public float BoardMetres;
        [Tooltip("The board's lower and upper edge over the ground, and the top of its stake.")]
        public Vector3 BoardHeights;
        public Color BaleTop, BaleSide, Stake;
        [Tooltip("The boards take these in turn.")]
        public Color[] Boards;
        [Tooltip("The one way in and out, at the start.")]
        [Min(0f)] public float GapMetres;
        [Tooltip("The gap's middle, metres from the start the way it is ridden.")]
        public float GapAtMetres;
        [Tooltip("On: the gap is on the rider's left.")]
        public bool GapOnTheLeft;

        [Header("Going up and coming down")]
        [Tooltip("How quickly the work spreads from the start both ways round, metres a second.")]
        [Min(1f)] public float SpreadMetresPerSecond;
        [Min(0.01f)] public float RaiseSeconds;

        public TrackEdgeFeel Feel;
    }
}
