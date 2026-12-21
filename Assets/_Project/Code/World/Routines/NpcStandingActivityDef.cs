using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Standing about at a station</b> (a customer at the bar, someone by the stove), as data: a turn of clips
    /// (<see cref="NpcClipRotation"/>), between which she stands at her idle as before. Presentation only: what is
    /// drawn is a pure function of the clock and her key (rule 5), and nothing is saved. A clip her skin does not
    /// draw is never picked, so on a skin without them she simply stands.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Standing Activity", fileName = "StandingActivity")]
    public sealed class NpcStandingActivityDef : NpcActivityDef
    {
        [Tooltip("The clips she plays while she stands here, a turn at a time.")]
        public NpcClipRotation Rotation = new NpcClipRotation();

        [Tooltip("Dig one tide-washed clam hole in front of this fixed station during the shift.")]
        public bool DigsClams;

        [Tooltip("Degrees she is turned off her station's heading while she stands here, so the camera sees a lean " +
                 "side-on rather than from behind. Which way is her key's (half the villagers turn left, half right), " +
                 "so two neighbours at a bar turn their own ways. 0 = she faces as her station says.")]
        [Range(0f, 90f)] public float TurnDegrees;

        [Tooltip("Distance to close along the lean axis, in ground metres. Only its component toward the " +
                 "counter moves her feet, so turning left or right keeps her in her gap between stools.")]
        public float StepMetres;

        [Tooltip("Clip with a resting drink on this counter. Empty for ordinary standing activities.")]
        public string DrinkRestState;

        public ClipPropSurface Surface => new ClipPropSurface
        {
            DrinkRestState = DrinkRestState,
            SipState = Rotation?.SipState,
        };

        /// <summary>Preserve the clip's reach to the counter while keeping the feet on the station normal.</summary>
        public Vector2 CounterStep(float stationHeading) =>
            HiddenHarbours.Core.SeatSorting.Ahead(stationHeading) * (StepMetres * Mathf.Cos(TurnDegrees * Mathf.Deg2Rad));

        /// <summary>The heading she is drawn at: her station's, turned by <see cref="TurnDegrees"/> to the side her
        /// key picks. Pure; allocation-free.</summary>
        public float FacingDegrees(float stationHeadingDegrees, uint keyHash) =>
            Mathf.Repeat(stationHeadingDegrees + ((keyHash & 1u) == 0u ? TurnDegrees : -TurnDegrees), 360f);
    }
}
